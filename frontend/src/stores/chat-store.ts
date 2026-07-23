/**
 * Store global do chat (Zustand).
 * Único dono do estado de conversas e mensagens; componentes
 * subscrevem via seletores e mutam estado apenas através das ações.
 */

import { create } from 'zustand'
import { api, ApiError, StreamInterruptedError } from '@/services/api'
import type { ConversationResponse, MessageResponse, MessagePageCursor } from '@/types/api'

/**
 * Variável privada do store para guardar o controller de streaming ativo.
 */
let activeStreamController: AbortController | null = null

/**
 * Cria um snapshot novo para que arrays e objetos não sejam partilhados entre resets.
 */
function createInitialState() {
  return {
    conversations: [],
    activeConversationId: null,
    messages: [],
    pendingImage: null,
    nextMessagesBefore: null,
    isLoadingPreviousMessages: false,
    isUploadingImage: false,
    isLoadingConversations: false,
    isLoadingMessages: false,
    isSending: false,
    error: null,
  }
}

/**
 * Forma completa do store: estado + ações
 */
export interface ChatState {
  // Estado
  conversations: ConversationResponse[]
  activeConversationId: string | null
  messages: MessageResponse[]
  pendingImage: File | null
  nextMessagesBefore: MessagePageCursor | null
  isLoadingPreviousMessages: boolean
  isUploadingImage: boolean
  isLoadingConversations: boolean
  isLoadingMessages: boolean
  isSending: boolean
  error: string | null

  // Ações
  loadConversations: () => Promise<void>
  selectConversation: (conversationId: string) => Promise<void>
  createConversation: (title: string) => Promise<void>
  startNewConversation: () => void
  sendMessage: (content: string) => Promise<void>
  renameConversation: (id: string, title: string) => Promise<void>
  deleteConversation: (id: string) => Promise<void>
  setPendingImage: (file: File | null) => void
  loadPreviousMessages: () => Promise<void>
  clearError: () => void
  reset: () => void
}

export const useChatStore = create<ChatState>((set, get) => ({
  // Estado inicial
  ...createInitialState(),

  /**
   * Carrega a lista de conversas (arranque da aplicação)
   */
  loadConversations: async () => {
    set({ isLoadingConversations: true, error: null })
    try {
      const conversations = await api.getConversations()
      set({ conversations, isLoadingConversations: false })
    } catch (err) {
      // A store converte falhas em estado para manter tratamento HTTP fora dos componentes.
      set({ error: toErrorMessage(err), isLoadingConversations: false })
    }
  },

  /**
   * Prepend de uma página anterior sem alterar a conversa ativa.
   */
  loadPreviousMessages: async () => {
    const conversationId = get().activeConversationId
    const before = get().nextMessagesBefore

    if (!conversationId || !before || get().isLoadingPreviousMessages) return

    set({ isLoadingPreviousMessages: true })

    try {
      const page = await api.getMessages(conversationId, before)

      if (get().activeConversationId === conversationId) {
        set((state) => ({
          messages: [...page.items, ...state.messages],
          nextMessagesBefore: page.nextBefore,
          isLoadingPreviousMessages: false,
        }))
      }
    } catch (error) {
      if (get().activeConversationId === conversationId) {
        set({
          error: toErrorMessage(error),
          isLoadingPreviousMessages: false,
        })
      }
    }
  },

  /**
   * Ativa uma conversa e carrega as suas mensagens
   */
  selectConversation: async (id: string) => {
    // Clique repetido = no-op, evita refetch e não cancela o stream atual
    if (id === get().activeConversationId) return

    // Cancela streaming em curso se o utilizador mudar de conversa a meio
    activeStreamController?.abort()
    activeStreamController = null

    // Limpa as mensagens senão o utilizador vê as mensagens da conversa anterior durante o fetch
    set({
      activeConversationId: id,
      messages: [],
      nextMessagesBefore: null,
      isLoadingPreviousMessages: false,
      isLoadingMessages: true,
      error: null,
    })
    try {
      const page = await api.getMessages(id)
      // guarda: se o utilizador clicou em outra conversa entretanto esta conversa fica obsoleta
      if (get().activeConversationId === id) {
        set({
          messages: page.items,
          nextMessagesBefore: page.nextBefore,
          isLoadingMessages: false,
        })
      }
    } catch (error) {
      if (get().activeConversationId === id) {
        set({ error: toErrorMessage(error), isLoadingMessages: false })
      }
    }
  },

  /**
   * Volta ao ecrã inicial sem criar conversa na API.
   * A conversa só nasce quando o utilizador envia a primeira mensagem (EmptyState).
   */
  startNewConversation: () => {
    activeStreamController?.abort()
    activeStreamController = null

    set({
      activeConversationId: null,
      messages: [],
      isLoadingMessages: false,
      error: null,
    })
  },

  /**
   * Cria uma nova conversa e ativa-a (fica vazia, pronta para receber mensagens)
   */
  createConversation: async (title: string) => {
    set({ error: null })
    try {
      const conversation = await api.createConversation({ title })
      set((state) => ({
        // unshift: a sidebar do design ordena por recência
        conversations: [conversation, ...state.conversations],
        activeConversationId: conversation.id,
        messages: [],
        isLoadingMessages: false, // cancela load pendente da conversa anterior
      }))
    } catch (err) {
      set({ error: toErrorMessage(err) })
      throw err
    }
  },

  /**
   * Envia mensagem na conversa ativa, consumindo a resposta em streaming:
   * Mantém updates otimistas enquanto recebe chunks e reconcilia com o backend
   * quando um pedido aceite perde o evento terminal. Apenas falhas anteriores à
   * aceitação restauram o input.
   */
  sendMessage: async (content: string) => {
    const conversationId = get().activeConversationId
    if (!conversationId || get().isSending) return

    const imageToSend = get().pendingImage
    let attachmentId: string | null = null
    let imageUrl: string | null = null

    if (imageToSend !== null) {
      set({ isUploadingImage: true })

      try {
        const uploaded = await api.uploadImage(conversationId, imageToSend)
        attachmentId = uploaded.attachmentId
        imageUrl = uploaded.imageUrl
      } finally {
        set({ isUploadingImage: false, pendingImage: null })
      }
    }

    // IDs temporários distinguem o estado otimista das mensagens persistidas.
    const optimisticMessage: MessageResponse = {
      id: `temp-${Date.now()}`, // Prefixo temp: nunca colide com Guid real
      role: 'user',
      content,
      imageUrl,
      createdAt: new Date().toISOString(),
    }

    const assistantDraftId = `streaming-${Date.now()}`
    const assistantDraft: MessageResponse = {
      id: assistantDraftId,
      role: 'assistant',
      content: '',
      imageUrl: null,
      createdAt: new Date().toISOString(),
    }

    set((state) => ({
      messages: [...state.messages, optimisticMessage, assistantDraft],
      isSending: true,
      error: null,
    }))

    // Permite cancelar o fetch se o utilizador mudar de conversa a meio
    const controller = new AbortController()
    activeStreamController = controller

    let pendingText = ''
    let animationFrameId: number | null = null

    /**
     * Aplica os chunks acumulados no máximo uma vez por frame
     */
    function flushPendingText(): void {
      animationFrameId = null

      if (pendingText.length === 0) return

      const text = pendingText
      pendingText = ''

      set((state) => ({
        messages: state.messages.map((message) =>
          message.id === assistantDraftId
            ? { ...message, content: message.content + text }
            : message
        ),
      }))
    }

    function cancelPendingFrame(): void {
      if (animationFrameId !== null) {
        cancelAnimationFrame(animationFrameId)
        animationFrameId = null
      }
      pendingText = ''
    }

    try {
      await api.sendMessageStream(
        conversationId,
        { content, attachmentId: null },
        {
          onChunk: (text) => {
            // Guard: se entretanto o utilizador mudou de conversa, ignora chunks tardios
            if (get().activeConversationId !== conversationId) return

            pendingText += text
            if (animationFrameId === null) {
              animationFrameId = requestAnimationFrame(flushPendingText)
            }
          },

          onDone: (response) => {
            cancelPendingFrame()
            if (get().activeConversationId !== conversationId) {
              // Mudou de conversa a meio -> só reordena a sidebar, não mexe em 'messages'
              set((state) => ({
                isSending: false,
                conversations: moveToTop(state.conversations, conversationId),
              }))
              return
            }

            set((state) => ({
              messages: [
                ...state.messages.filter(
                  (m) => m.id !== optimisticMessage.id && m.id !== assistantDraftId
                ),
                response.userMessage,
                response.assistantMessage,
              ],
              isSending: false,
              conversations: moveToTop(state.conversations, conversationId),
            }))
          },

          onError: (message, persistedUserMessage) => {
            cancelPendingFrame()
            // 'message' já chega em português da camada services/api.
            // Não lança: api.sendMessageStream resolve normalmente depois de
            // chamar onError, por isso o rollback é feito aqui, não no catch.
            if (get().activeConversationId !== conversationId) {
              // A navegação já removeu as mensagens desta conversa
              set((state) => ({
                isSending: false,
                conversations: moveToTop(state.conversations, conversationId),
              }))
              return
            }

            set((state) => ({
              // O utilizador já está persistido. Remove apenas as versões temporárias
              // e insere a mensagem confirmada pelo backend
              messages: [
                ...state.messages.filter(
                  (item) => item.id !== optimisticMessage.id && item.id !== assistantDraftId
                ),
                persistedUserMessage,
              ],
              conversations: moveToTop(state.conversations, conversationId),
              isSending: false,
              error: message,
            }))
          },
        },
        controller.signal
      )
    } catch (err) {
      cancelPendingFrame()
      // Mudar de conversa cancela o stream de forma esperada; não mostra erro
      // nem repõe no input o texto de uma conversa que deixou de estar ativa.
      if (err instanceof DOMException && err.name === 'AbortError') {
        set({ isSending: false })
        return
      }

      if (err instanceof StreamInterruptedError) {
        if (get().activeConversationId !== conversationId) {
          set((state) => ({
            isSending: false,
            conversations: moveToTop(state.conversations, conversationId),
          }))
          return
        }

        try {
          const persistedMessages = await api.getMessages(conversationId)

          if (get().activeConversationId === conversationId) {
            set((state) => ({
              messages: persistedMessages.items,
              nextMessagesBefore: persistedMessages.nextBefore,
              conversations: moveToTop(state.conversations, conversationId),
              isSending: false,
              error: err.message,
            }))
          }
        } catch {
          if (get().activeConversationId === conversationId) {
            set((state) => ({
              // A mensagem do utilizador pode já estar persistida.
              // Remove apenas o draft da resposta que ficou incompleto.
              messages: state.messages.filter((message) => message.id !== assistantDraftId),
              conversations: moveToTop(state.conversations, conversationId),
              isSending: false,
              error: err.message,
            }))
          }
        }
        return
      }

      // Sem uma resposta HTTP bem-sucedida, o backend não confirmou a persistência.
      // O rollback permite ao input restaurar o texto para uma nova tentativa segura.
      if (get().activeConversationId === conversationId) {
        set((state) => ({
          messages: state.messages.filter(
            (m) => m.id !== optimisticMessage.id && m.id !== assistantDraftId
          ),
          error: toErrorMessage(err),
        }))
      }
      set({ isSending: false })
      throw err
    } finally {
      if (activeStreamController === controller) {
        activeStreamController = null
      }
    }
  },

  /**
   * Renomeia uma conversa com update otimista e rollback em falha.
   * Relança o erro para o componente decidir como o apresentar (toast).
   */
  renameConversation: async (id: string, newTitle: string) => {
    const previousConversation = get().conversations.find((c) => c.id === id)
    if (previousConversation === undefined) return

    set((state) => ({
      conversations: state.conversations.map((c) => (c.id === id ? { ...c, title: newTitle } : c)),
    }))

    try {
      const updated = await api.renameConversation(id, { title: newTitle })
      // A resposta é a fonte de verdade para UpdatedAt e para o título normalizado.
      set((state) => ({
        conversations: state.conversations.map((c) => (c.id === id ? updated : c)),
      }))
    } catch (err) {
      // Rollback: repõe o título antigo
      set((state) => ({
        conversations: state.conversations.map((c) => (c.id === id ? previousConversation : c)),
      }))
      throw err
    }
  },

  /**
   * Apaga uma conversa. Sem update otimista (ação destrutiva) —
   * se a conversa apagada era a ativa, reinicia o ecrã como
   * startNewConversation().
   */
  deleteConversation: async (id: string) => {
    await api.deleteConversation(id)

    set((state) => {
      const remaining = state.conversations.filter((c) => c.id !== id)
      if (state.activeConversationId !== id) {
        // A conversa apagada não era a ativa -> só remove da lista
        return { conversations: remaining }
      }

      // A conversa ativa foi apagada -> volta para a conversa mais recente
      activeStreamController?.abort()
      activeStreamController = null
      return {
        conversations: remaining,
        activeConversationId: null,
        messages: [],
      }
    })
  },

  /** Define a imagem pendente de envio (ou limpa com null). */
  setPendingImage: (file: File | null) => set({ pendingImage: file }),

  clearError: () => set({ error: null }),

  reset: () => {
    // O stream pode continuar a produzir chunks depois de o utilizador terminar a sessão.
    // Abortá-lo antes de limpar o estado impede repovoamento tardio do store.
    activeStreamController?.abort()
    activeStreamController = null
    set(createInitialState())
  },
}))

/**
 * Helpers privados do módulo
 */
function toErrorMessage(err: unknown): string {
  if (err instanceof ApiError) {
    return err.message
  }
  // Mensagem custom para falha de rede: O TypeError do fetch
  return 'Não foi possível contactar o servidor. Verifica se o backend está em execução.'
}

function moveToTop(conversations: ConversationResponse[], id: string): ConversationResponse[] {
  const index = conversations.findIndex((c) => c.id === id)
  if (index === -1) return conversations

  const target = conversations[index]
  return [target, ...conversations.filter((c) => c.id !== id)]
}
