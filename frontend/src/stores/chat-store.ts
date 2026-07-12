/**
 * Store global do chat (Zustand).
 * Único dono do estado de conversas e mensagens; componentes
 * subscrevem via seletores e mutam estado apenas através das ações.
 */

import { create } from 'zustand';
import { api, ApiError } from '@/services/api';
import type {
  ConversationResponse,
  MessageResponse,
} from '@/types/api';

/**
 * Forma completa do store: estado + ações
 */
export interface ChatState {
  // Estado
  conversations: ConversationResponse[];
  activeConversationId: string | null;
  messages: MessageResponse[];
  isLoadingConversations: boolean;
  isLoadingMessages: boolean;
  isSending: boolean;
  error: string | null;

  // Ações
  loadConversations: () => Promise<void>;
  selectConversation: (conversationId: string) => Promise<void>
  createConversation: (title: string) => Promise<void>
  startNewConversation: () => void
  sendMessage: (content: string) => Promise<void>
  clearError: () => void;
}

export const useChatStore = create<ChatState>((set, get) => ({

  // Estado inicial
  conversations: [],
  activeConversationId: null,
  messages: [],
  isLoadingConversations: false,
  isLoadingMessages: false,
  isSending: false,
  error: null,

  /**
   * Carrega a lista de conversas (arranque da aplicação)
   */
  loadConversations: async () => {
    set({ isLoadingConversations: true, error: null });
    try {
      const conversations = await api.getConversations();
      set({ conversations, isLoadingConversations: false });
    } catch (err) {
      // toErrorMessage: converter execeção em estado -> componentes nunca trazem try/catch
      set({ error: toErrorMessage(err), isLoadingConversations: false });
    }
  },

  /**
   * Ativa uma conversa e carrega as suas mensagens
   */
  selectConversation: async (id: string) => {
    // Clique repetido = no-op, evita refetch inútil
    if (id === get().activeConversationId) return;

    // Limpa as mensagens senão o utilizador vê as mensagens da conversa anterior durante o fetch
    set({ activeConversationId: id, messages: [], isLoadingMessages: true, error: null });
    try {
      const messages = await api.getMessages(id);
      // guarda: se o utilizador clicou em outra conversa entretanto esta conversa fica obsoleta
      if (get().activeConversationId === id) {
        set({ messages, isLoadingMessages: false });
      }
    } catch (err) {
      if (get().activeConversationId === id) {
        set({ error: toErrorMessage(err), isLoadingMessages: false });
      }
    }
  },

  /**
   * Volta ao ecrã inicial sem criar conversa na API.
   * A conversa só nasce quando o utilizador envia a primeira mensagem (EmptyState).
   */
  startNewConversation: () => {
    set({
      activeConversationId: null,
      messages: [],
      isLoadingMessages: false,
      error: null,
    });
  },

  /**
   * Cria uma nova conversa e ativa-a (fica vazia, pronta para receber mensagens)
   */
  createConversation: async (title: string) => {
    set({ error: null });
    try {
      const conversation = await api.createConversation({ title });
      set(state => ({
        // unshift: a sidebar do design ordena por recência
        conversations: [conversation, ...state.conversations],
        activeConversationId: conversation.id,
        messages: [],
        isLoadingMessages: false, // cancela load pendente da conversa anterior
      }));
    } catch (err) {
      set({ error: toErrorMessage(err) });
      throw err;
    }
  },

  /**
   * Envia mensagem na conversa ativa com update otimista:
   *         1. mostra já a mensagem do utilizador (id temporário)
   *         2. mostra TypingIndicator enquanto aguarda o Claude (síncrono, sem streaming)
   *         3. substitui pela resposta real (userMessage + assistantMessage)
   *        4. em falha: remove a otimista e relança para o input repor o texto
   */
  sendMessage: async (content: string) => {
    const conversationId = get().activeConversationId;
    if (!conversationId || get().isSending) return;

    // Guard isSending: Enter repetido enquanto o Claude responde
    // não pode disparar 2 pedidos paralelos na mesma conversa

    // 1) Update otimista: mostra já a mensagem do utilizador (id temporário)
    const optimisticMessage: MessageResponse = {
      id: `temp-${Date.now()}`, // Prefixo temp: nunca colide com Guid real
      role: 'user',
      content,
      imageUrl: null,
      createdAt: new Date().toISOString(),
    };
    set(state => ({
      messages: [...state.messages, optimisticMessage],
      isSending: true,
      error: null,
    }));
    
    try {
      // 2) Espera síncrona: o TypingIndicator está visível via isSending
      const response = await api.sendMessage(conversationId, { content });

      // 3) Substituir a otimista pelas versões reais da DB
      if (get().activeConversationId !== conversationId) {
        set(state => ({
          isSending: false,
          conversations: moveToTop(state.conversations, conversationId),
        }));
        return;
      }

      set(state => ({
        messages: [
          ...state.messages.filter(m => m.id !== optimisticMessage.id),
          response.userMessage,
          response.assistantMessage,
        ],
        isSending: false,
        // Reordenar a sidebar, esta conversa agora é a mais recente
        conversations: moveToTop(state.conversations, conversationId),
      }));
    } catch (err) {
      // 4) Rollback da otimista: remove a otimista e relança para o input repor o texto
      if (get().activeConversationId === conversationId) {
        set(state => ({
          messages: state.messages.filter(m => m.id !== optimisticMessage.id),
          error: toErrorMessage(err),
        }));
      }
      set({ isSending: false });
      throw err;
    }
  },

  clearError: () => set({ error: null }),
}));

/**
 * Helpers privados do módulo
 */
function toErrorMessage(err: unknown): string {
  if (err instanceof ApiError) {
    return err.message;
  }
  // Mensagem custom para falha de rede: O TypeError do fetch
  return 'Não foi possível contactar o servidor. Verifica se o backend está em execução.';
}

function moveToTop(conversations: ConversationResponse[], id: string): ConversationResponse[] {
  const index = conversations.findIndex(c => c.id === id);
  if (index === -1) return conversations;

  const target = conversations[index];
  return [target, ...conversations.filter(c => c.id !== id)];
}