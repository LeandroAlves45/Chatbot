/**
 * Respostas que o backend retorna para o frontend
 */

/**
 * Conversa devolvida pela API
 * Espelha ConversationResponse do backend
 */
export interface ConversationResponse {
  id: string
  title: string
  createdAt: string
  updatedAt: string
}

/**
 * Mensagem devolvida pela API
 */
export interface MessageResponse {
  id: string
  role: 'user' | 'assistant'
  content: string
  imageUrl: string | null
  createdAt: string
}

/**
 * Página de mensagens ordenadas da mais antiga para a mais recente.
 */
export interface MessagesPageResponse {
  items: MessageResponse[]
  nextBefore: MessagePageCursor | null
}

export interface MessagePageCursor {
  createdAt: string
  id: string
}

/**
 * Resposta do envio de mensagem: eco da mensagem do utilizador(
 * com id/data reais da DB) + resposta do LLM. Espelha SendMessageResponse do backend
 */
export interface SendMessageResponse {
  userMessage: MessageResponse
  assistantMessage: MessageResponse
}

/**
 * Pedidos que o frontend envia para o backend
 */

/**
 * Body de POST /api/conversations
 * Espelha CreateConversationRequest do backend
 */
export interface CreateConversationRequest {
  title: string
}

/**
 * Body do envio. Pelo menos content ou attachmentId deve existir.
 */
export interface SendMessageRequest {
  content: string
  attachmentId: string | null
}

/**
 * Body de PATCH /api/conversations/{id}
 * Espelha RenameConversationRequest do backend
 */
export interface RenameConversationRequest {
  title: string
}

/**
 * Resultado do upload privado.
 */
export interface UploadAttachmentResponse {
  attachmentId: string
  imageUrl: string
}
