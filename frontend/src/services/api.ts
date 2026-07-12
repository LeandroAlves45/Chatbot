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
  MessageResponse
} from '@/types/api';

/**
 * Erro lançado quando a API responde com status não-2xx
 * (ex.: POST /api/conversations devolve 201 em sucesso).
 * Transporta o status HTTP e a mensagem de erro do backend. ({ error })
 */
export class ApiError extends Error {
  public readonly status: number;

  constructor(status: number, message: string) {
    super(message);
    this.status = status;
    this.name = 'ApiError';
  }
}

// Módulo privado: só o request() precisa da base URL
const BASE_URL = import.meta.env.VITE_API_URL;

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
  });

  if (!response.ok) {
    let errorMessage = 'Ocorreu um erro inesperado';
    try {
      const body = await response.json();
      if (body.error) {
        errorMessage = body.error;
      }
    } catch {
      // Body não-JSON (ex.: servidor caiu a meio) — mantém a mensagem default
      // em vez de mascarar o erro original com um SyntaxError de parsing
    }
    throw new ApiError(response.status, errorMessage);
  }

  return response.json() as Promise<T>;
}

/**
 * GET /api/conversations
 * Lista todas as conversas do utilizador (mais recentes primeiro)
 */
export async function getConversations(): Promise<ConversationResponse[]> {
  return request<ConversationResponse[]>('/api/conversations');
}

/**
 * POST /api/conversations
 * Cria uma nova conversa com um título preenchido pelo utilizador
 */
export async function createConversation(body: CreateConversationRequest): Promise<ConversationResponse> {
  return request<ConversationResponse>('/api/conversations', {
    method: 'POST',
    body: JSON.stringify(body),
  });
}

/**
 * GET /api/conversations/{id}/messages
 * Lista todas as mensagens da conversa por ordem cronológica
 */
export async function getMessages(conversationId: string): Promise<MessageResponse[]> {
  return request<MessageResponse[]>(`/api/conversations/${conversationId}/messages`);
}

/**
 * POST /api/conversations/{id}/messages
 * Envia uma nova mensagem e espera pela resposta do LLM
 * Sprint 2 será em streaming, neste momento é síncrono
 */
export async function sendMessage(
  conversationId: string,
  body: SendMessageRequest
): Promise<SendMessageResponse> {
  return request<SendMessageResponse>(`/api/conversations/${conversationId}/messages`, {
    method: 'POST',
    body: JSON.stringify(body),
  });
}

/**
 * Export agregado da camada API.
 * o store consome `api.sendMessage(...)` e os testes fazem
 * vi.mock('@/services/api') substituindo este objeto de uma só vez.
 */
export const api = { getConversations, createConversation, getMessages, sendMessage };
