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
  UploadImageResponse,
} from '@/types/api'

/**
 * Traduz erros técnicos do backend para português de Portugal.
 */
const HTTP_ERROR_MESSAGES: Readonly<Partial<Record<number, string>>> = {
  400: 'Os dados fornecidos são inválidos.',
  404: 'A conversa não foi encontrada.',
  500: 'O servidor encontrou um erro inesperado. Tenta novamente.',
}

const STREAM_ERROR_MESSAGES: Readonly<Partial<Record<string, string>>> = {
  STREAM_FAILED: 'Falha ao comunicar com o Claude. Tenta novamente.',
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
 * Função privada genérica -> o coração da camada de acesso à API
 * genérica <T> -> quem chama declara o tipo de resposta
 */
async function request<T>(path: string, options?: RequestInit): Promise<T> {
  const response = await fetch(`${BASE_URL}${path}`, {
    ...options,
    headers: {
      'Content-Type': 'application/json',
      ...options?.headers,
    },
  })

  if (!response.ok) {
    throw new ApiError(response.status, toHttpErrorMessage(response.status))
  }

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
 * Lista todas as mensagens da conversa por ordem cronológica
 */
export async function getMessages(conversationId: string): Promise<MessageResponse[]> {
  return request<MessageResponse[]>(`/api/conversations/${conversationId}/messages`)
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
  const response = await fetch(`${BASE_URL}/api/conversations/${conversationId}/messages`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(body),
    signal,
  })

  if (!response.ok) {
    // Sem HTTP 2xx, o endpoint não confirmou a persistência da mensagem.
    throw new ApiError(response.status, toHttpErrorMessage(response.status))
  }

  if (!response.body) {
    throw new StreamInterruptedError('O servidor não devolveu um stream válido.')
  }

  // O endpoint prepara e persiste a mensagem antes de devolver HTTP 200.
  // Qualquer falha posterior exige reconciliação, não rollback do input.
  const reader = response.body.getReader()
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

    // Um chunk de rede pode conter zero, um ou vários blocos SSE completos.
    while (buffer.includes('\n\n')) {
      const endIndex = buffer.indexOf('\n\n')
      const bruteBlock = buffer.slice(0, endIndex)
      buffer = buffer.slice(endIndex + 2)

      const { event, data } = parseSseBlock(bruteBlock)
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
        const errorPayload = payload as StreamErrorPayload

        callbacks.onError(toStreamErrorMessage(errorPayload.error.code), errorPayload.userMessage)
        return
      }
    }
  }

  throw new StreamInterruptedError(
    'O streaming foi interrompido antes de terminar. Tenta novamente.'
  )
}

/**
 * Faz o parsing de um bloco SSE bruto ("event: X\ndata: Y") nas suas duas
 * partes. Função privada do módulo, testável isoladamente.
 */
function parseSseBlock(bruteBlock: string): { event: string; data: string } {
  const lines = bruteBlock.split('\n')
  let event = ''
  let data = ''

  for (const line of lines) {
    if (line.startsWith('event:')) {
      event = line.slice(7)
    } else if (line.startsWith('data:')) {
      data = line.slice(6)
    }
  }

  return { event, data }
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
 * Envia uma imagem para a conversa e devolve a URL relativa gerada pelo backend
 * Não usa request<T> porque  o corpo é FormData, não JSON
 */
export async function uploadImage(
  conversationId: string,
  file: File
): Promise<UploadImageResponse> {
  const formData = new FormData()
  formData.append('image', file)

  const response = await fetch(`${BASE_URL}/api/conversations/${conversationId}/attachments`, {
    method: 'POST',
    body: formData,
  })

  if (!response.ok) {
    throw new ApiError(response.status, toHttpErrorMessage(response.status))
  }
  return response.json() as Promise<UploadImageResponse>
}

/**
 * DELETE /api/conversations/{id}
 * Apaga uma conversa e mensagens associadas
 */
export async function deleteConversation(conversationId: string): Promise<void> {
  const response = await fetch(`${BASE_URL}/api/conversations/${conversationId}`, {
    method: 'DELETE',
  })

  if (!response.ok) {
    throw new ApiError(response.status, toHttpErrorMessage(response.status))
  }
  // 204 No Content -> sucesso sem resposta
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
}
