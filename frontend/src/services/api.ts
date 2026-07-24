/**
 * Camada de acesso à API do Chatbot.
 * Única porta de saída HTTP da aplicação — componentes e stores
 * nunca chamam fetch diretamente.
 */

import type {
  ConversationResponse,
  CreateConversationRequest,
  SendMessageRequest,
  SendMessageResponse,
  MessageResponse,
  RenameConversationRequest,
  MessagePageCursor,
  MessagesPageResponse,
  UploadAttachmentResponse,
} from '@/types/api'
import { extractSseEvents } from '@/lib/sse-parser'
import { supabase } from '@/lib/supabase'

/**
 * Traduz erros técnicos do backend para português de Portugal.
 */
const HTTP_ERROR_MESSAGES: Readonly<Partial<Record<number, string>>> = {
  400: 'Os dados fornecidos são inválidos.',
  401: 'A sessão expirou. Inicia sessão novamente.',
  403: 'Esta conta não tem autorização para usar a aplicação.',
  404: 'A conversa não foi encontrada.',
  500: 'O servidor encontrou um erro inesperado. Tenta novamente.',
}

const STREAM_ERROR_MESSAGES: Readonly<Partial<Record<string, string>>> = {
  upstream_failure: 'Falha ao comunicar com o Claude. Tenta novamente.',
  empty_assistant_response: 'O Claude não devolveu resposta. Tenta novamente.',
}

/**
 * Converte um status HTTP numa mensagem segura em português para o utilizador.
 * O texto recebido do backend é técnico e não é apresentado diretamente,
 * porque segue a convenção interna em inglês.
 */
function toHttpErrorMessage(status: number): string {
  return HTTP_ERROR_MESSAGES[status] ?? 'Ocorreu um erro inesperado. Tenta novamente.'
}

/**
 * Converte o código estável de um evento SSE numa mensagem em português.
 * A UI depende do code, não do texto técnico do backend.
 */
function toStreamErrorMessage(code: string): string {
  return STREAM_ERROR_MESSAGES[code] ?? 'O streaming foi interrompido. Tenta novamente.'
}

/**
 * Callbacks invocados durante o streaming de uma resposta do Claude.
 * onChunk pode ser chamado várias vezes; onDone ou onError são sempre
 * a última chamada (mutuamente exclusivos — nunca os dois).
 */
export interface StreamCallbacks {
  onChunk: (text: string) => void
  onDone: (response: SendMessageResponse) => void
  onError: (message: string, userMessage: MessageResponse) => void
}

interface StreamErrorPayload {
  error: {
    code: string
    message: string
  }
  userMessage: MessageResponse
}

/**
 * Erro lançado quando a API responde com status não-2xx
 * (ex.: POST /api/conversations devolve 201 em sucesso).
 * Transporta o status HTTP e a mensagem de erro do backend. ({ error })
 */
export class ApiError extends Error {
  public readonly status: number

  constructor(status: number, message: string) {
    super(message)
    this.status = status
    this.name = 'ApiError'
  }
}

/**
 * Indica que o backend aceitou e persistiu a mensagem do utilizador, mas o
 * frontend perdeu o evento terminal do stream. Permite reconciliar com a API
 * sem restaurar o input e arriscar um envio duplicado.
 */
export class StreamInterruptedError extends Error {
  constructor(message: string) {
    super(message)
    this.name = 'StreamInterruptedError'
  }
}

// Módulo privado: só o request() precisa da base URL
const BASE_URL = import.meta.env.VITE_API_URL

/**
 * Constrói headers autenticados com o access token mais recente do SDK.
 * Pedir a sessão em cada chamada permite usar tokens renovados sem duplicar estado.
 */
async function createAuthenticatedHeaders(initialHeaders?: HeadersInit): Promise<Headers> {
  const { data, error } = await supabase.auth.getSession()
  const accessToken = data.session?.access_token

  if (error || !accessToken) {
    throw new ApiError(401, toHttpErrorMessage(401))
  }

  const headers = new Headers(initialHeaders)
  headers.set('Authorization', `Bearer ${accessToken}`)
  return headers
}

/**
 * Converte respostas HTTP falhadas no erro seguro da aplicação.
 * Uma resposta 401 remove a sessão local para o gate voltar ao ecrã de login.
 */
async function ensureSuccessfulResponse(response: Response): Promise<void> {
  if (response.ok) return

  if (response.status === 401) {
    await supabase.auth.signOut({ scope: 'local' })
  }

  throw new ApiError(response.status, toHttpErrorMessage(response.status))
}

/**
 * Executa pedidos JSON autenticados e devolve o corpo tipado.
 */
async function request<T>(path: string, options?: RequestInit): Promise<T> {
  const requestHeaders = new Headers(options?.headers)
  requestHeaders.set('Content-Type', 'application/json')

  const headers = await createAuthenticatedHeaders(requestHeaders)
  const response = await fetch(`${BASE_URL}${path}`, {
    ...options,
    headers,
  })

  await ensureSuccessfulResponse(response)
  return response.json() as Promise<T>
}

/**
 * GET /api/conversations
 * Lista todas as conversas do utilizador (mais recentes primeiro)
 */
export async function getConversations(): Promise<ConversationResponse[]> {
  return request<ConversationResponse[]>('/api/conversations')
}

/**
 * POST /api/conversations
 * Cria uma nova conversa com um título preenchido pelo utilizador
 */
export async function createConversation(
  body: CreateConversationRequest
): Promise<ConversationResponse> {
  return request<ConversationResponse>('/api/conversations', {
    method: 'POST',
    body: JSON.stringify(body),
  })
}

/**
 * GET /api/conversations/{id}/messages
 * Obtém uma página do histórico. O cursor representa a primeira mensagem da
 * página atual e permite pedir mensagens anteriores sem offsets instáveis.
 */
export async function getMessages(
  conversationId: string,
  before?: MessagePageCursor | null
): Promise<MessagesPageResponse> {
  const query = new URLSearchParams({ take: '50' })

  if (before) {
    query.set('beforeCreatedAt', before.createdAt)
    query.set('beforeId', before.id)
  }

  return request<MessagesPageResponse>(
    `/api/conversations/${conversationId}/messages?${query.toString()}`
  )
}

/**
 * POST /api/conversations/{id}/messages, consumido como stream SSE.
 * ApiError representa rejeição anterior à persistência. Depois de HTTP 200,
 * uma falha de transporte ou protocolo usa StreamInterruptedError porque a
 * mensagem do utilizador já precisa de ser reconciliada com o backend.
 */
export async function sendMessageStream(
  conversationId: string,
  body: SendMessageRequest,
  callbacks: StreamCallbacks,
  signal?: AbortSignal
): Promise<void> {
  const headers = await createAuthenticatedHeaders({
    'Content-Type': 'application/json',
  })

  const response = await fetch(`${BASE_URL}/api/conversations/${conversationId}/messages`, {
    method: 'POST',
    headers,
    body: JSON.stringify(body),
    signal,
  })

  // Sem HTTP 2xx, o endpoint não confirmou a persistência da mensagem
  await ensureSuccessfulResponse(response)

  // O endpoint prepara e persiste a mensagem antes de devolver HTTP 200.
  // Qualquer falha posterior exige reconciliação, não rollback do input.
  const stream = response.body

  if (stream === null) {
    // Um Http 200 confirma a aceitação, mas sem body não existe um streaming consumível.
    throw new StreamInterruptedError('O servidor não devolveu um stream válido. Tenta novamente.')
  }
  const reader = stream.getReader()
  const decoder = new TextDecoder()
  let buffer = ''

  while (true) {
    let readResult: ReadableStreamReadResult<Uint8Array>

    try {
      readResult = await reader.read()
    } catch (error) {
      if (error instanceof DOMException && error.name === 'AbortError') {
        throw error
      }

      throw new StreamInterruptedError(
        'O streaming foi interrompido antes de terminar. Tenta novamente.'
      )
    }

    const { done, value } = readResult
    if (done) break

    // O decoder mantém caracteres multibyte que chegam divididos entre chunks de rede.
    buffer += decoder.decode(value, { stream: true })

    const extracted = extractSseEvents(buffer)
    buffer = extracted.remainder

    for (const { event, data } of extracted.events) {
      let payload: unknown

      try {
        payload = JSON.parse(data)
      } catch {
        throw new StreamInterruptedError(
          'O servidor devolveu um evento de streaming inválido. Tenta novamente.'
        )
      }

      if (event === 'chunk') {
        callbacks.onChunk((payload as { text: string }).text)
      } else if (event === 'done') {
        callbacks.onDone(payload as SendMessageResponse)
        return
      } else if (event === 'error') {
        const streamError = payload as StreamErrorPayload
        callbacks.onError(toStreamErrorMessage(streamError.error.code), streamError.userMessage)
        return
      }
    }
  }

  throw new StreamInterruptedError(
    'O streaming foi interrompido antes de terminar. Tenta novamente.'
  )
}

/**
 * PATCH /api/conversations/{id}
 * Renomeia uma conversa existente
 */
export async function renameConversation(
  conversationId: string,
  body: RenameConversationRequest
): Promise<ConversationResponse> {
  return request<ConversationResponse>(`/api/conversations/${conversationId}`, {
    method: 'PATCH',
    body: JSON.stringify(body),
  })
}

/**
 * POST /api/conversations/{id}/attachments
 * Carrega uma imagem para storage privado e devolve a identidade opaca.
 * O Content-Type fica a cargo do browser para preservar o boundary multipart.
 */
export async function uploadImage(
  conversationId: string,
  file: File
): Promise<UploadAttachmentResponse> {
  const formData = new FormData()
  formData.append('file', file)

  const headers = await createAuthenticatedHeaders()

  const response = await fetch(`${BASE_URL}/api/conversations/${conversationId}/attachments`, {
    method: 'POST',
    headers,
    body: formData,
  })

  await ensureSuccessfulResponse(response)
  return response.json() as Promise<UploadAttachmentResponse>
}

/**
 * DELETE /api/conversations/{id}
 * Apaga uma conversa e mensagens associadas
 */
export async function deleteConversation(conversationId: string): Promise<void> {
  const headers = await createAuthenticatedHeaders()
  const response = await fetch(`${BASE_URL}/api/conversations/${conversationId}`, {
    method: 'DELETE',
    headers,
  })

  await ensureSuccessfulResponse(response)
}

/**
 * Obtêm um objeto privado com o bearer token atual
 */
export async function fetchPrivateImage(relativeUrl: string, signal?: AbortSignal): Promise<Blob> {
  const headers = await createAuthenticatedHeaders()
  const response = await fetch(`${BASE_URL}${relativeUrl}`, {
    headers,
    signal,
  })

  await ensureSuccessfulResponse(response)
  return response.blob()
}

/**
 * Export agregado da camada API.
 */
export const api = {
  getConversations,
  createConversation,
  getMessages,
  sendMessageStream,
  renameConversation,
  uploadImage,
  deleteConversation,
  fetchPrivateImage,
}
