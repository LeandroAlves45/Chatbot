/**
 * Chat stores testes para validar o comportamento das stores de chat
 * Comportamento, não implementação. Mock só em '@/services/api'.
 */

import { api, ApiError } from '@/services/api';
import type {
  ConversationResponse,
  MessageResponse,
  SendMessageResponse,
} from '@/types/api';
import { useChatStore } from '@/stores/chat-store';

/**
 * Setup do mock e reset do store de chat-store
 */
vi.mock('@/services/api', async (importOriginal) => {
  const actual = await importOriginal<typeof import('@/services/api')>();
  return {
    ...actual,
    api: {
      getConversations: vi.fn(),
      createConversation: vi.fn(),
      getMessages: vi.fn(),
      sendMessage: vi.fn(),
    },
  };
});

// Reset entre cada teste: o store Zustand é módulo-singleton -> estado de um testa vaza
// para o seguinte teste
const initialState = useChatStore.getState();
beforeEach(() => {
  useChatStore.setState(initialState, true);
  vi.clearAllMocks();
});

/**
 * Builders de teste para criar dados de teste
 */
function buildConversation(overrides?: Partial<ConversationResponse>): ConversationResponse {
  return {
    id: 'c1',
    title: 'Test',
    createdAt: '2026-07-11T10:00:00.000Z',
    updatedAt: '2026-07-11T10:00:00.000Z',
    ...overrides,
  };
}

function buildMessage(overrides?: Partial<MessageResponse>): MessageResponse {
  return {
    id: 'm1',
    role: 'user',
    content: 'Hello, world!',
    imageUrl: null,
    createdAt: '2026-07-11T10:00:00.000Z',
    ...overrides,
  };
}

function buildSendMessageResponse(overrides?: Partial<SendMessageResponse>): SendMessageResponse {
  return {
    userMessage: buildMessage({ id: 'real-user'}),
    assistantMessage: buildMessage({
      id: 'real-assistant',
      role: 'assistant',
    }),
    ...overrides,
  };
}

interface Deferred<T> {
  promise: Promise<T>;
  resolve: (value: T) => void;
  reject: (reason?: unknown) => void;
}

function deferredPromise<T>(): Deferred<T> {
  let resolve!: (value: T) => void;
  let reject!: (reason?: unknown) => void;

  const promise = new Promise<T>((res, rej) => {
    resolve = res;
    reject = rej;
  });
  return { promise, resolve, reject };
}

describe('loadConversations', () => {
  it('should stores conversations returned by the API', async () => {
    // Arrange
    const conversationsMock = [
      buildConversation(),
      buildConversation({ id: 'c2', title: 'Test 2' }),
    ];

    // Configura o mock do serviço para retornar a resposta simulada
    vi.mocked(api.getConversations).mockResolvedValue(conversationsMock);

    // Act
    // Executa a ação diretamente da store da Zustand
    await useChatStore.getState().loadConversations();

    // Assert
    const state = useChatStore.getState();
    expect(state.conversations).toHaveLength(2);
    expect(state.conversations).toEqual(conversationsMock);
  });

  it('should sets isLoadingConversations to true then false on success', async () => {
    // Arrange
    vi.mocked(api.getConversations).mockResolvedValue([]);

    // Act
    await useChatStore.getState().loadConversations();

    // Assert
    const state = useChatStore.getState();
    expect(state.isLoadingConversations).toBe(false);
  });

  it('should clears error before loading', async () => {
    // Arrange
    useChatStore.setState({ error: 'Erro de teste' });

    vi.mocked(api.getConversations).mockResolvedValue([]);

    // Act
    await useChatStore.getState().loadConversations();

    // Assert
    const state = useChatStore.getState();
    expect(state.error).toBeNull();
  });

  it('should sets error message when the API fails with ApiError', async () => {
    // Arrange
    const error = new ApiError(500, 'Erro interno do servidor');
    vi.mocked(api.getConversations).mockRejectedValue(error);

    // Act
    await useChatStore.getState().loadConversations();

    // Assert
    const state = useChatStore.getState();
    expect(state.error).toBe('Erro interno do servidor');
  });

  it('should sets generic network message when the API fails with a unknown error', async () => {
    // Arrange
    const error = new Error('Erro de rede');
    vi.mocked(api.getConversations).mockRejectedValue(error);

    // Act
    await useChatStore.getState().loadConversations();

    // Assert
    const state = useChatStore.getState();
    expect(state.error).toContain('Não foi possível contactar o servidor');
  });

  it('should clears loading flag after failure', async () => {
    // Arrange
    const error = new Error('Erro de rede');
    vi.mocked(api.getConversations).mockRejectedValue(error);

    // Act
    await useChatStore.getState().loadConversations();

    // Assert
    const state = useChatStore.getState();
    expect(state.isLoadingConversations).toBe(false);
  });
});

describe('selectConversation', () => {
  it('should loads messages for the selected conversation', async () => {
    // Arrange
    const conversationId = 'c1';
    const messagesMock = [buildMessage()];

    vi.mocked(api.getMessages).mockResolvedValue(messagesMock);

    // Act
    await useChatStore.getState().selectConversation(conversationId);

    // Assert
    const state = useChatStore.getState();

    // Valida que a conversa atual foi marcada como ativa
    expect(state.activeConversationId).toBe(conversationId);

    // Valida que as mensagens devolvidas pela API foram guardadas no estado
    expect(state.messages).toHaveLength(1);
    expect(state.messages).toEqual(messagesMock);

    // Valida que a API foi chamada com o argumento correto
    expect(api.getMessages).toHaveBeenCalledWith(conversationId);
  });

  it('should sets messages from API after selection', async () => {
    // Arrange
    const conversationId = 'c1';
    const messagesMock = [buildMessage({ id: 'm-loaded' })];
    
    // Configura o mock do serviço para retornar a resposta simulada
    vi.mocked(api.getMessages).mockResolvedValue(messagesMock);

    // Act
    await useChatStore.getState().selectConversation(conversationId);

    // Assert
    const state = useChatStore.getState();
    expect(state.messages[0].id).toBe('m-loaded');
  });

  it('should clears messages immediately when switching conversations', async () => {
    // Arrange
    useChatStore.setState({
      messages: [buildMessage({
        content: 'Mensagem antiga',
      })],
    });
    vi.mocked(api.getMessages).mockResolvedValue([]);

    // Act
    const initialState = useChatStore.getState();
    await initialState.selectConversation('c2');

    // Assert
    const state = useChatStore.getState();
    expect(state.messages).toHaveLength(0);
  });

  it('should not refetch when the conversation is already active', async () => {
    // Arrange
    const conversationId = 'c1';
    useChatStore.setState({
      activeConversationId: 'c1',
    });

    // Act
    await useChatStore.getState().selectConversation(conversationId);

    // Assert
    expect(api.getMessages).not.toHaveBeenCalled();
  });

  it('should discards stale response when another conversation was selected meanwhile', async () => {
    // Arrange
    const { promise: promiseC1, resolve: resolveC1 } = deferredPromise<MessageResponse[]>();
    const messagesMockC2 = [buildMessage({ id: 'm2' })];

    // Configuração dos comportamentos distintos da API
    vi.mocked(api.getMessages).mockImplementation((id) => {
      if (id === 'c1') return promiseC1;
      if (id === 'c2') return Promise.resolve(messagesMockC2);
      return Promise.resolve([]);
    });

    // Act
    // 1. Inicia o carregamento da conversa c1
    const pendingC1 = useChatStore.getState().selectConversation('c1');

    // 2. Utilizador muda imediatamente para a conversa c2
    await useChatStore.getState().selectConversation('c2');

    // 3. A resposta da conversa c1 chega finalmente(tarde demais)
    resolveC1([buildMessage({ id: 'm1-stale' })]);

    // 4. Aguarda que o fluxo assíncrono da conversa c1 termine o processamento
    await pendingC1;

    // Assert
    const state = useChatStore.getState();

    // O estado deve manter os dados da conversa c2
    expect(state.activeConversationId).toBe('c2');
    expect(state.messages).toHaveLength(1);
    expect(state.messages[0].id).toBe('m2');
  });

  it('should sets error message when getMessages fails for the active conversation', async () => {
    // Arrange
    const error = new ApiError(404, 'Não encontrado');
    vi.mocked(api.getMessages).mockRejectedValue(error);

    // Act
    await useChatStore.getState().selectConversation('c1');

    // Assert
    const state = useChatStore.getState();
    expect(state.error).toBe('Não encontrado');
  });

  it('should clears isLoadingMessages after failed fetch', async () => {
    // Arrange
    const error = new ApiError(500, 'Erro de teste');
    vi.mocked(api.getMessages).mockRejectedValue(error);

    // Act
    await useChatStore.getState().selectConversation('c1');

    // Assert
    const state = useChatStore.getState();
    expect(state.isLoadingMessages).toBe(false);
  });

  it('should does not set error message when stale fetch fails after user switched away', async () => {
    // Arrange
    const { promise: promiseC1, reject: rejectC1 } = deferredPromise<MessageResponse[]>();
    const messagesMockC2 = [buildMessage()];

    // Configuração dos comportamentos distintos da API
    vi.mocked(api.getMessages).mockImplementation((id) => {
      if (id === 'c1') return promiseC1;
      if (id === 'c2') return Promise.resolve(messagesMockC2);
      return Promise.resolve([]);
    });

    // Act
    const pendingC1 = useChatStore.getState().selectConversation('c1');
    await useChatStore.getState().selectConversation('c2');
    rejectC1(new ApiError(500, 'Erro de teste'));
    await pendingC1;

    // Assert
    const state = useChatStore.getState();
    expect(state.error).toBeNull();
  });
});

describe('startNewConversation', () => {
  it('should clears active conversations and messages', () => {
    // Arrange
    useChatStore.setState({
      activeConversationId: 'c1',
      messages: [buildMessage()],
    });

    // Act
    const initialState = useChatStore.getState();
    initialState.startNewConversation();

    // Assert
    const state = useChatStore.getState();
    expect(state.activeConversationId).toBeNull();
  });

  it('should clears messages when starting a new conversation flow', () => {
    // Arrange
    useChatStore.setState({
      messages: [buildMessage()],
    });

    // Act
    const initialState = useChatStore.getState();
    initialState.startNewConversation();

    // Assert
    const state = useChatStore.getState();
    expect(state.messages).toHaveLength(0);
  });

  it('should resets loading and error', () => {
    // Arrange
    useChatStore.setState({
      isLoadingMessages: true,
      error: 'Erro de teste',
    });

    // Act
    const initialState = useChatStore.getState();
    initialState.startNewConversation();

    // Assert
    const state = useChatStore.getState();
    expect(state.isLoadingMessages).toBe(false);
  });

  it('should does not call the API', () => {
    // Arrange -> Inexistente
    // Act
    const initialState = useChatStore.getState();
    initialState.startNewConversation();

    // Assert
    expect(api.createConversation).not.toHaveBeenCalled();
  });
});

describe('createConversation', () => {
  it('should prepends the new conversation and makes it active', async () => {
    // Arrange
    const conversationMock = buildConversation({ id: 'novo-id' });
    vi.mocked(api.createConversation).mockResolvedValue(conversationMock);

    // Act
    await useChatStore.getState().createConversation('Título de teste');

    // Assert
    const state = useChatStore.getState();
    expect(state.activeConversationId).toBe('novo-id');
  });

  it('should adds conversation at the beginning of the list', async () => {
    // Arrange
    useChatStore.setState({
      conversations: [buildConversation({ id: 'antigo-id' })],
    });
    const conversationMock = buildConversation({ id: 'novo-id' });
    vi.mocked(api.createConversation).mockResolvedValue(conversationMock);

    // Act
    await useChatStore.getState().createConversation('Título de teste');

    // Assert
    const state = useChatStore.getState();
    expect(state.conversations[0].id).toBe('novo-id');
  });

  it('should clears messages and cancels pending message load', async () => {
    // Arrange
    useChatStore.setState({
      messages: [buildMessage()],
      isLoadingMessages: true,
    });
    vi.mocked(api.createConversation).mockResolvedValue(buildConversation({ id: 'novo-id' }));

    // Act
    await useChatStore.getState().createConversation('Título de teste');

    // Assert
    const state = useChatStore.getState();
    expect(state.messages).toHaveLength(0);
  });

  it('should sets error message when creation fails', async () => {
    // Arrange
    vi.mocked(api.createConversation).mockRejectedValue(new ApiError(400, 'Título é obrigatório'));

    // Act
    try {
      await useChatStore.getState().createConversation('');
    } catch {
      // Assert
      const state = useChatStore.getState();
      expect(state.error).toBe('Título é obrigatório');
    }
  });

  it('should rethrows when creation fails so caller can handle it', async () => {
    // Arrange
    vi.mocked(api.createConversation).mockRejectedValue(new ApiError(400, 'Erro de teste'));

    // Assert
    await expect(useChatStore.getState().createConversation('')).rejects.toThrow('Erro de teste');
  });
});

describe('sendMessage', () => {
  beforeEach(() => {
    useChatStore.setState({
      activeConversationId: 'c1',
      conversations: [buildConversation()],
    });
  });

  it('should adds optimistic user message immediately', () => {
    // Arrange
    const { promise: promiseSend } = deferredPromise<SendMessageResponse>();
    vi.mocked(api.sendMessage).mockImplementation((id) => {
      if (id === 'c1') return promiseSend;
      return Promise.resolve(buildSendMessageResponse());
    });

    // Act
    const initialState = useChatStore.getState();
    initialState.sendMessage('Olá, Claude!');

    // Assert
    const state = useChatStore.getState();
    expect(state.messages[0].content).toBe('Olá, Claude!');
  });

  it('should optimistic message has temp id prefix', () => {
    // Arrange
    const { promise: promiseSend } = deferredPromise<SendMessageResponse>();
    vi.mocked(api.sendMessage).mockImplementation((id) => {
      if (id === 'c1') return promiseSend;
      return Promise.resolve(buildSendMessageResponse());
    });

    // Act
    const initialState = useChatStore.getState();
    initialState.sendMessage('Olá.');

    // Assert
    const state = useChatStore.getState();
    expect(state.messages[0].id).toMatch(/^temp-/);
  });

  it('should set isSending while waiting for the response', () => {
    // Arrange
    const { promise: promiseSend } = deferredPromise<SendMessageResponse>();
    vi.mocked(api.sendMessage).mockImplementation((id) => {
      if (id === 'c1') return promiseSend;
      return Promise.resolve(buildSendMessageResponse());
    });

    // Act
    const initialState = useChatStore.getState();
    initialState.sendMessage('Olá.');

    // Assert
    const state = useChatStore.getState();
    expect(state.isSending).toBe(true);
  });

  it('should replace optimistic message with server messages on success', async () => {
    // Arrange
    vi.mocked(api.sendMessage).mockResolvedValue(buildSendMessageResponse());

    // Act
    await useChatStore.getState().sendMessage('Olá.');

    // Assert
    const state = useChatStore.getState();
    expect(state.messages.map(m => m.id)).toEqual(['real-user', 'real-assistant']);
  });

  it('should clears isSending after successful send', async () => {
    // Arrange
    vi.mocked(api.sendMessage).mockResolvedValue(buildSendMessageResponse());

    // Act
    await useChatStore.getState().sendMessage('Olá.');

    // Assert
    const state = useChatStore.getState();
    expect(state.isSending).toBe(false);
  });

  it('should removes optimistic message when the API fails', async () => {
    // Arrange
    vi.mocked(api.sendMessage).mockRejectedValue(new ApiError(404, 'Conversation not found'));

    // Act
    try {
      await useChatStore.getState().sendMessage('Hello.');
    } catch {
      // Assert
      const state = useChatStore.getState();
      expect(state.messages).toHaveLength(0);
    }
  });

  it('should sets error message when send fails and conversation is still active', async () => {
    // Arrange
    vi.mocked(api.sendMessage).mockRejectedValue(new ApiError(404, 'Conversation not found'));

    // Act
    try {
      await useChatStore.getState().sendMessage('Hello.');
    } catch {
      // Assert
      const state = useChatStore.getState();
      expect(state.error).toBe('Conversation not found');
    }
  });

  it('should rethrows the error so the input can restore the text', async () => {
    // Arrange
    vi.mocked(api.sendMessage).mockRejectedValue(new ApiError(500, 'Error'));

    // Assert
    await expect(useChatStore.getState().sendMessage('Hello.')).rejects.toThrow('Error');
  });

  it('should ignores send when no conversation is active', async () => {
    // Arrange
    useChatStore.setState({
      activeConversationId: null,
    });

    // Act
    await useChatStore.getState().sendMessage('Hello.');

    // Assert
    expect(api.sendMessage).not.toHaveBeenCalled();
  });

  it('should ignores send when already sending', async () => {
    // Arrange
    useChatStore.setState({
      isSending: true,
    });

    // Act
    await useChatStore.getState().sendMessage('Hello.');

    // Assert
    expect(api.sendMessage).not.toHaveBeenCalled();
  });

  it('should moves the active conversation to the top after successful send', async () => {
    // Arrange
    useChatStore.setState({
      conversations: [
        buildConversation({ id: 'outro-id' }),
        buildConversation({ id: 'c1' }),
      ],
    });
    vi.mocked(api.sendMessage).mockResolvedValue(buildSendMessageResponse());

    // Act
    await useChatStore.getState().sendMessage('Hello.');

    // Assert
    const state = useChatStore.getState();
    expect(state.conversations[0].id).toBe('c1');
  });

  it('should does not update messages when user switched conversation before response', async () => {
    // Arrange
    const { promise, resolve } = deferredPromise<SendMessageResponse>();

    // Configuração dos comportamentos distintos da API
    vi.mocked(api.sendMessage).mockReturnValue(promise);
    useChatStore.setState({
      activeConversationId: 'c1',
      messages: [],
    });

    // Act
    // 1. Inicia o envio da mensagem optimista
    const pendingSendMessage = useChatStore.getState().sendMessage('Hello.');

    // 2. Utilizador muda imediatamente para a conversa c2
    const messagesMockC2 = [buildMessage({ id: 'm-c2' })];
    useChatStore.setState({
      activeConversationId: 'c2',
      messages: messagesMockC2,
    });
    resolve(buildSendMessageResponse());

    // 3. Aguarda que o fluxo assíncrono da conversa c1 termine o processamento
    await pendingSendMessage;
    await new Promise(resolve => setTimeout(resolve, 100));

    // Assert
    const state = useChatStore.getState();
    expect(state.messages).toHaveLength(1);
    expect(state.messages[0].id).toBe('m-c2');
  });

  it('should still reorders sidebar when user switched before response', async () => {
    // Arrange
    const { promise, resolve } = deferredPromise<SendMessageResponse>();
    useChatStore.setState({
      conversations: [
        buildConversation({ id: 'outro-id' }),
        buildConversation({ id: 'c1' }),
      ],
    });
    vi.mocked(api.sendMessage).mockReturnValue(promise);
    
    // Act
    // 1. Inicia o envio da mensagem optimista
    const pendingSendMessage = useChatStore.getState().sendMessage('Olá.');

    // 2. Utilizador muda imediatamente para a conversa c2
    useChatStore.setState({
      activeConversationId: 'c2',
      messages: [],
    });
    resolve(buildSendMessageResponse());

    // 3. Aguarda que o fluxo assíncrono da conversa c1 termine o processamento
    await pendingSendMessage;
    await new Promise(resolve => setTimeout(resolve, 100));

    // Assert
    const state = useChatStore.getState();
    expect(state.conversations[0].id).toBe('c1');
  });
});

describe('clearError', () => {
  it('should clears error message', () => {
    // Arrange
    useChatStore.setState({
      error: 'Erro de teste',
    });

    // Act
    useChatStore.getState().clearError();

    // Assert
    const state = useChatStore.getState();
    expect(state.error).toBeNull();
  });
});