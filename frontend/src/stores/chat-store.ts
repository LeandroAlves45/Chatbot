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
 * Variável privada do store para guardar o controller de streaming ativo.
 */
let activeStreamController: AbortController | null = null;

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
    // Clique repetido = no-op, evita refetch e não cancela o stream atual
    if (id === get().activeConversationId) return;

    // Cancela streaming em curso se o utilizador mudar de conversa a meio
    activeStreamController?.abort();
    activeStreamController = null;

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
    activeStreamController?.abort();
    activeStreamController = null;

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
   * Envia mensagem na conversa ativa, consumindo a resposta em streaming:
   *   1. mostra já a mensagem do utilizador (id temporário)
   *   2. cria uma mensagem "em construção" do assistant (content vazio)
   *   3. a cada chunk recebido, cresce o content dessa mensagem
   *   4. quando o streaming termina, substitui as duas mensagens temporárias
   *      pelas versões reais da BD (userMessage + assistantMessage)
   *   5. em erro: remove ambas as temporárias e relança para o input repor o texto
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

    // 2) Mensagem "em construção" do assistant
    const assistantDraftId = `streaming-${Date.now()}`;
    const assistantDraft: MessageResponse = {
      id: assistantDraftId,
      role: 'assistant',
      content: '',
      imageUrl: null,
      createdAt: new Date().toISOString(),
    };

    set(state => ({
      messages: [...state.messages, optimisticMessage, assistantDraft],
      isSending: true,
      error: null,
    }));

    // Permite cancelar o fetch se o utilizador mudar de conversa a meio
    const controller = new AbortController();
    activeStreamController = controller;
    const streamOutcome = { errorMessage: null as string | null };
    
    try {
      // 3) Consome o streaming do Claude
      await api.sendMessageStream(conversationId, { content }, {

        onChunk: (text) => {
          // Guard: se entretanto o utilizador mudou de conversa, ignora chunks tardios
          if (get().activeConversationId !== conversationId) return;
          set(state => ({
            messages: state.messages.map(m => 
              m.id === assistantDraftId 
                ? { ...m, content: m.content + text }
                : m
            ),
          }))
        },

        onDone: (response) => {
          if (get().activeConversationId !== conversationId) {
            // Mudou de conversa a meio -> só reordena a sidebar, não mexe em 'messages'
            set(state => ({
              isSending: false,
              conversations: moveToTop(state.conversations, conversationId),
            }));
            return;
          }

          set(state => ({
            messages: [
              ...state.messages.filter(m =>
                m.id !== optimisticMessage.id && m.id !== assistantDraftId
              ),
              response.userMessage,
              response.assistantMessage,
            ],
            isSending: false,
            conversations: moveToTop(state.conversations, conversationId),
          }));
        },

        onError: (message) => {
          // 'message' já chega em português da camada services/api
          // O rollback fica centralizado no catch para também restaurar o input.
          streamOutcome.errorMessage = message;
        },
      }, controller.signal);

      if (streamOutcome.errorMessage) {
        throw new ApiError(0, streamOutcome.errorMessage);
      }
    } catch (err) {
      // Mudar de conversa cancela o stream de forma esperada; não mostra erro
      // nem repõe no input o texto de uma conversa que deixou de estar ativa.
      if (err instanceof DOMException && err.name === 'AbortError') {
        set({ isSending: false });
        return;
      }

      // 4) Erro de rede/fetch em si (não um "onError" do negócio) -> mesmo rollback
      if (get().activeConversationId === conversationId) {
        set(state => ({
          messages: state.messages.filter(m =>
            m.id !== optimisticMessage.id && m.id !== assistantDraftId
          ),
          error: toErrorMessage(err),
        }));
      }
      set({ isSending: false });
      throw err;
    } finally {
      if (activeStreamController === controller) {
        activeStreamController = null;
      }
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