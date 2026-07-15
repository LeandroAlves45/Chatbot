/**
 * Respostas que o backend retorna para o frontend
 */

/**
 * Conversa devolvida pela API
 * Espelha ConversationResponse do backend
 */
export interface ConversationResponse {
  id: string;
  title: string;
  createdAt: string;
  updatedAt: string;
}

/**
 * Mensagem de uma conversa. Espelha MessageResponse do backend
 */
export interface MessageResponse {
  id: string;
  role: 'user' | 'assistant';
  content: string;
  imageUrl: string | null;
  createdAt: string;
}

/**
 * Resposta do envio de mensagem: eco da mensagem do utilizador(
 * com id/data reais da DB) + resposta do LLM. Espelha SendMessageResponse do backend
 */
export interface SendMessageResponse {
  userMessage: MessageResponse;
  assistantMessage: MessageResponse;
}

/**
 * Pedidos que o frontend envia para o backend
 */

/**
 * Body de POST /api/conversations
 * Espelha CreateConversationRequest do backend
 */
export interface CreateConversationRequest {
  title: string;
}

/**
 * Body de POST /api/conversations/{id}/messages
 * Espelha SendMessageRequest do backend
 */
export interface SendMessageRequest {
  content: string;
  imageUrl?: string | null;
}

/**
 * Body de PATCH /api/conversations/{id}
 * Espelha RenameConversationRequest do backend
 */
export interface RenameConversationRequest {
  title: string;
}

/**
 * Resposta de POST /api/conversations/{id}/attachments
 */
export interface UploadImageResponse {
  imageUrl: string;
}
