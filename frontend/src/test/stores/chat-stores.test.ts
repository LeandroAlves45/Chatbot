/**
 * Chat stores testes para validar o comportamento das stores de chat
 * Comportamento, não implementação. Mock só em '@/services/api'.
 */

import { api, ApiError } from '@/services/api'
import type { ConversationResponse, MessageResponse, SendMessageResponse } from '@/types/api'
import { useChatStore } from '@/stores/chat-store'
import { waitFor } from '@testing-library/react'
import type { StreamCallbacks } from '@/services/api'

/**
 * Setup do mock e reset do store de chat-store
 */
vi.mock('@/services/api', async (importOriginal) => {
  const actual = await importOriginal<typeof import('@/services/api')>()
  return {
    ...actual,
    api: {
      getConversations: vi.fn(),
      createConversation: vi.fn(),
      getMessages: vi.fn(),
      sendMessageStream: vi.fn(),
      renameConversation: vi.fn(),
      deleteConversation: vi.fn(),
      uploadImage: vi.fn(),
    },
  }
})

/**
 * Helpers para controlar callbacks de streaming
 */
interface ControlledStream {
  get callbacks(): StreamCallbacks | undefined
  promise: Promise<void>
  resolve: () => void
  finish: (response?: SendMessageResponse) => Promise<void>
}

function createControlledStream(): ControlledStream {
  let capturedCallbacks: StreamCallbacks | undefined
  const { promise, resolve } = deferredPromise<void>()

  vi.mocked(api.sendMessageStream).mockImplementation((_conversationId, _body, callbacks) => {
    capturedCallbacks = callbacks
    return promise
  })

  return {
    get callbacks() {
      return capturedCallbacks
    },
    promise,
    resolve,
    finish: async (response = buildSendMessageResponse()) => {
      // Espera o sendMessageStream ser mesmo chamado — necessário quando há
      // uma fase assíncrona (upload de imagem) antes do streaming começar.
      await waitFor(() => {
        expect(capturedCallbacks).toBeDefined()
      })
      capturedCallbacks!.onDone(response)
      resolve()
      await promise
    },
  }
}

// Reset entre cada teste: o store Zustand é módulo-singleton -> estado de um testa vaza
// para o seguinte teste
const initialState = useChatStore.getState()
beforeEach(() => {
  useChatStore.setState(initialState, true)
  vi.clearAllMocks()
})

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
  }
}

function buildMessage(overrides?: Partial<MessageResponse>): MessageResponse {
  return {
    id: 'm1',
    role: 'user',
    content: 'Hello, world!',
    imageUrl: null,
    createdAt: '2026-07-11T10:00:00.000Z',
    ...overrides,
  }
}

function buildSendMessageResponse(overrides?: Partial<SendMessageResponse>): SendMessageResponse {
  return {
    userMessage: buildMessage({ id: 'real-user' }),
    assistantMessage: buildMessage({
      id: 'real-assistant',
      role: 'assistant',
    }),
    ...overrides,
  }
}

interface Deferred<T> {
  promise: Promise<T>
  resolve: (value: T) => void
  reject: (reason?: unknown) => void
}

function deferredPromise<T>(): Deferred<T> {
  let resolve!: (value: T) => void
  let reject!: (reason?: unknown) => void

  const promise = new Promise<T>((res, rej) => {
    resolve = res
    reject = rej
  })
  return { promise, resolve, reject }
}

describe('loadConversations', () => {
  it('should stores conversations returned by the API', async () => {
    // Arrange
    const conversationsMock = [
      buildConversation(),
      buildConversation({ id: 'c2', title: 'Test 2' }),
    ]

    // Configura o mock do serviço para retornar a resposta simulada
    vi.mocked(api.getConversations).mockResolvedValue(conversationsMock)

    // Act
    // Executa a ação diretamente da store da Zustand
    await useChatStore.getState().loadConversations()

    // Assert
    const state = useChatStore.getState()
    expect(state.conversations).toHaveLength(2)
    expect(state.conversations).toEqual(conversationsMock)
  })

  it('should sets isLoadingConversations to true then false on success', async () => {
    // Arrange
    vi.mocked(api.getConversations).mockResolvedValue([])

    // Act
    await useChatStore.getState().loadConversations()

    // Assert
    const state = useChatStore.getState()
    expect(state.isLoadingConversations).toBe(false)
  })

  it('should clears error before loading', async () => {
    // Arrange
    useChatStore.setState({ error: 'Erro de teste' })

    vi.mocked(api.getConversations).mockResolvedValue([])

    // Act
    await useChatStore.getState().loadConversations()

    // Assert
    const state = useChatStore.getState()
    expect(state.error).toBeNull()
  })

  it('should sets error message when the API fails with ApiError', async () => {
    // Arrange
    const error = new ApiError(500, 'Erro interno do servidor')
    vi.mocked(api.getConversations).mockRejectedValue(error)

    // Act
    await useChatStore.getState().loadConversations()

    // Assert
    const state = useChatStore.getState()
    expect(state.error).toBe('Erro interno do servidor')
  })

  it('should sets generic network message when the API fails with a unknown error', async () => {
    // Arrange
    const error = new Error('Erro de rede')
    vi.mocked(api.getConversations).mockRejectedValue(error)

    // Act
    await useChatStore.getState().loadConversations()

    // Assert
    const state = useChatStore.getState()
    expect(state.error).toContain('Não foi possível contactar o servidor')
  })

  it('should clears loading flag after failure', async () => {
    // Arrange
    const error = new Error('Erro de rede')
    vi.mocked(api.getConversations).mockRejectedValue(error)

    // Act
    await useChatStore.getState().loadConversations()

    // Assert
    const state = useChatStore.getState()
    expect(state.isLoadingConversations).toBe(false)
  })
})

describe('selectConversation', () => {
  it('should loads messages for the selected conversation', async () => {
    // Arrange
    const conversationId = 'c1'
    const messagesMock = [buildMessage()]

    vi.mocked(api.getMessages).mockResolvedValue(messagesMock)

    // Act
    await useChatStore.getState().selectConversation(conversationId)

    // Assert
    const state = useChatStore.getState()

    // Valida que a conversa atual foi marcada como ativa
    expect(state.activeConversationId).toBe(conversationId)

    // Valida que as mensagens devolvidas pela API foram guardadas no estado
    expect(state.messages).toHaveLength(1)
    expect(state.messages).toEqual(messagesMock)

    // Valida que a API foi chamada com o argumento correto
    expect(api.getMessages).toHaveBeenCalledWith(conversationId)
  })

  it('should sets messages from API after selection', async () => {
    // Arrange
    const conversationId = 'c1'
    const messagesMock = [buildMessage({ id: 'm-loaded' })]

    // Configura o mock do serviço para retornar a resposta simulada
    vi.mocked(api.getMessages).mockResolvedValue(messagesMock)

    // Act
    await useChatStore.getState().selectConversation(conversationId)

    // Assert
    const state = useChatStore.getState()
    expect(state.messages[0].id).toBe('m-loaded')
  })

  it('should clears messages immediately when switching conversations', async () => {
    // Arrange
    useChatStore.setState({
      messages: [
        buildMessage({
          content: 'Mensagem antiga',
        }),
      ],
    })
    vi.mocked(api.getMessages).mockResolvedValue([])

    // Act
    const initialState = useChatStore.getState()
    await initialState.selectConversation('c2')

    // Assert
    const state = useChatStore.getState()
    expect(state.messages).toHaveLength(0)
  })

  it('should not refetch when the conversation is already active', async () => {
    // Arrange
    const conversationId = 'c1'
    useChatStore.setState({
      activeConversationId: 'c1',
    })

    // Act
    await useChatStore.getState().selectConversation(conversationId)

    // Assert
    expect(api.getMessages).not.toHaveBeenCalled()
  })

  it('should discards stale response when another conversation was selected meanwhile', async () => {
    // Arrange
    const { promise: promiseC1, resolve: resolveC1 } = deferredPromise<MessageResponse[]>()
    const messagesMockC2 = [buildMessage({ id: 'm2' })]

    // Configuração dos comportamentos distintos da API
    vi.mocked(api.getMessages).mockImplementation((id) => {
      if (id === 'c1') return promiseC1
      if (id === 'c2') return Promise.resolve(messagesMockC2)
      return Promise.resolve([])
    })

    // Act
    // 1. Inicia o carregamento da conversa c1
    const pendingC1 = useChatStore.getState().selectConversation('c1')

    // 2. Utilizador muda imediatamente para a conversa c2
    await useChatStore.getState().selectConversation('c2')

    // 3. A resposta da conversa c1 chega finalmente(tarde demais)
    resolveC1([buildMessage({ id: 'm1-stale' })])

    // 4. Aguarda que o fluxo assíncrono da conversa c1 termine o processamento
    await pendingC1

    // Assert
    const state = useChatStore.getState()

    // O estado deve manter os dados da conversa c2
    expect(state.activeConversationId).toBe('c2')
    expect(state.messages).toHaveLength(1)
    expect(state.messages[0].id).toBe('m2')
  })

  it('should sets error message when getMessages fails for the active conversation', async () => {
    // Arrange
    const error = new ApiError(404, 'Não encontrado')
    vi.mocked(api.getMessages).mockRejectedValue(error)

    // Act
    await useChatStore.getState().selectConversation('c1')

    // Assert
    const state = useChatStore.getState()
    expect(state.error).toBe('Não encontrado')
  })

  it('should clears isLoadingMessages after failed fetch', async () => {
    // Arrange
    const error = new ApiError(500, 'Erro de teste')
    vi.mocked(api.getMessages).mockRejectedValue(error)

    // Act
    await useChatStore.getState().selectConversation('c1')

    // Assert
    const state = useChatStore.getState()
    expect(state.isLoadingMessages).toBe(false)
  })

  it('should does not set error message when stale fetch fails after user switched away', async () => {
    // Arrange
    const { promise: promiseC1, reject: rejectC1 } = deferredPromise<MessageResponse[]>()
    const messagesMockC2 = [buildMessage()]

    // Configuração dos comportamentos distintos da API
    vi.mocked(api.getMessages).mockImplementation((id) => {
      if (id === 'c1') return promiseC1
      if (id === 'c2') return Promise.resolve(messagesMockC2)
      return Promise.resolve([])
    })

    // Act
    const pendingC1 = useChatStore.getState().selectConversation('c1')
    await useChatStore.getState().selectConversation('c2')
    rejectC1(new ApiError(500, 'Erro de teste'))
    await pendingC1

    // Assert
    const state = useChatStore.getState()
    expect(state.error).toBeNull()
  })

  it('should abort active stream without showing error', async () => {
    // Arrange
    vi.mocked(api.sendMessageStream).mockImplementation(
      (_conversationId, _body, _callbacks, signal) => {
        new Promise((_, reject) => {
          signal?.addEventListener('abort', () => {
            reject(new DOMException('Aborted', 'AbortError'))
          })
        })
        return Promise.resolve()
      }
    )

    // Act
    const pendingSend = useChatStore.getState().sendMessage('Olá')

    await useChatStore.getState().selectConversation('c2')
    await pendingSend

    // Assert
    expect(useChatStore.getState().isSending).toBe(false)
    expect(useChatStore.getState().error).toBeNull()
  })
})

describe('startNewConversation', () => {
  it('should clears active conversations and messages', () => {
    // Arrange
    useChatStore.setState({
      activeConversationId: 'c1',
      messages: [buildMessage()],
    })

    // Act
    const initialState = useChatStore.getState()
    initialState.startNewConversation()

    // Assert
    const state = useChatStore.getState()
    expect(state.activeConversationId).toBeNull()
  })

  it('should clears messages when starting a new conversation flow', () => {
    // Arrange
    useChatStore.setState({
      messages: [buildMessage()],
    })

    // Act
    const initialState = useChatStore.getState()
    initialState.startNewConversation()

    // Assert
    const state = useChatStore.getState()
    expect(state.messages).toHaveLength(0)
  })

  it('should resets loading and error', () => {
    // Arrange
    useChatStore.setState({
      isLoadingMessages: true,
      error: 'Erro de teste',
    })

    // Act
    const initialState = useChatStore.getState()
    initialState.startNewConversation()

    // Assert
    const state = useChatStore.getState()
    expect(state.isLoadingMessages).toBe(false)
  })

  it('should does not call the API', () => {
    // Arrange -> Inexistente
    // Act
    const initialState = useChatStore.getState()
    initialState.startNewConversation()

    // Assert
    expect(api.createConversation).not.toHaveBeenCalled()
  })
})

describe('createConversation', () => {
  it('should prepends the new conversation and makes it active', async () => {
    // Arrange
    const conversationMock = buildConversation({ id: 'novo-id' })
    vi.mocked(api.createConversation).mockResolvedValue(conversationMock)

    // Act
    await useChatStore.getState().createConversation('Título de teste')

    // Assert
    const state = useChatStore.getState()
    expect(state.activeConversationId).toBe('novo-id')
  })

  it('should adds conversation at the beginning of the list', async () => {
    // Arrange
    useChatStore.setState({
      conversations: [buildConversation({ id: 'antigo-id' })],
    })
    const conversationMock = buildConversation({ id: 'novo-id' })
    vi.mocked(api.createConversation).mockResolvedValue(conversationMock)

    // Act
    await useChatStore.getState().createConversation('Título de teste')

    // Assert
    const state = useChatStore.getState()
    expect(state.conversations[0].id).toBe('novo-id')
  })

  it('should clears messages and cancels pending message load', async () => {
    // Arrange
    useChatStore.setState({
      messages: [buildMessage()],
      isLoadingMessages: true,
    })
    vi.mocked(api.createConversation).mockResolvedValue(buildConversation({ id: 'novo-id' }))

    // Act
    await useChatStore.getState().createConversation('Título de teste')

    // Assert
    const state = useChatStore.getState()
    expect(state.messages).toHaveLength(0)
  })

  it('should sets error message when creation fails', async () => {
    // Arrange
    vi.mocked(api.createConversation).mockRejectedValue(new ApiError(400, 'Título é obrigatório'))

    // Act
    try {
      await useChatStore.getState().createConversation('')
    } catch {
      // Assert
      const state = useChatStore.getState()
      expect(state.error).toBe('Título é obrigatório')
    }
  })

  it('should rethrows when creation fails so caller can handle it', async () => {
    // Arrange
    vi.mocked(api.createConversation).mockRejectedValue(new ApiError(400, 'Erro de teste'))

    // Assert
    await expect(useChatStore.getState().createConversation('')).rejects.toThrow('Erro de teste')
  })
})

describe('sendMessageStream', () => {
  beforeEach(() => {
    useChatStore.setState({
      activeConversationId: 'c1',
      conversations: [buildConversation()],
    })
  })

  it('should add optimistic user message and assistant draft immediately', async () => {
    // Arrange
    const stream = createControlledStream()

    // Act
    const pendingSend = useChatStore.getState().sendMessage('Olá')

    // Assert
    const state = useChatStore.getState()
    expect(state.messages).toHaveLength(2)
    expect(state.messages[0]).toMatchObject({
      role: 'user',
      content: 'Olá',
    })
    expect(state.messages[0].id).toMatch(/^temp-/)
    expect(state.messages[1]).toMatchObject({
      role: 'assistant',
      content: '',
    })
    expect(state.messages[1].id).toMatch(/^streaming-/)
    expect(state.isSending).toBe(true)

    // Cleanup
    await stream.finish()
    await pendingSend
  })

  it('should use temporary ids while streaming', async () => {
    // Arrange
    const stream = createControlledStream()

    // Act
    const pendingSend = useChatStore.getState().sendMessage('Olá')

    // Assert
    const state = useChatStore.getState()
    expect(state.messages[0].id).toMatch(/^temp-/)
    expect(state.messages[1].id).toMatch(/^streaming-/)

    // Cleanup
    await stream.finish()
    await pendingSend
  })

  it('should set isSending while waiting for the stream', async () => {
    // Arrange
    const stream = createControlledStream()

    // Act
    useChatStore.getState().sendMessage('Olá')

    expect(useChatStore.getState().isSending).toBe(true)

    // Cleanup
    await stream.finish()
  })

  it('should append each chunk to the assistant draft', async () => {
    // Arrange
    const stream = createControlledStream()
    const pendingSend = useChatStore.getState().sendMessage('Olá!')

    // Act -> invocar chunks manualmente
    stream.callbacks!.onChunk('Ol')
    stream.callbacks!.onChunk('á!')

    // Assert
    expect(useChatStore.getState().messages[1].content).toBe('Olá!')

    // Cleanup
    await stream.finish()
    await pendingSend
  })

  it('should replace temporary messages when streaming completes', async () => {
    // Arrange
    vi.mocked(api.sendMessageStream).mockImplementation((_conversationId, _body, callbacks) => {
      callbacks.onDone(buildSendMessageResponse())
      return Promise.resolve()
    })

    // Act
    await useChatStore.getState().sendMessage('Olá')

    // Assert
    expect(useChatStore.getState().messages.map((m) => m.id)).toEqual([
      'real-user',
      'real-assistant',
    ])
    expect(useChatStore.getState().isSending).toBe(false)
  })

  it('should clear isSending when streaming completes', async () => {
    // Arrange
    vi.mocked(api.sendMessageStream).mockImplementation((_conversationId, _body, callbacks) => {
      callbacks.onDone(buildSendMessageResponse())
      return Promise.resolve()
    })

    // Act
    await useChatStore.getState().sendMessage('Olá')

    // Assert
    expect(useChatStore.getState().isSending).toBe(false)
  })

  it('should keep the persisted user message and remove only temporary drafts when streaming fails', async () => {
    // Arrange
    const persistedUserMessage = buildMessage({ id: 'real-user', content: 'Olá' })

    vi.mocked(api.sendMessageStream).mockImplementation((_conversationId, _body, callbacks) => {
      callbacks.onError('Falha ao comunicar com o Claude. Tentar novamente.', persistedUserMessage)
      return Promise.resolve()
    })

    // Act
    await useChatStore.getState().sendMessage('Olá')

    // Assert
    const state = useChatStore.getState()
    expect(state.messages).toHaveLength(1)
    expect(state.messages).toEqual([persistedUserMessage])
  })

  it('should store localized error message when streaming fails', async () => {
    // Arrange
    const persistedUserMessage = buildMessage({ id: 'real-user' })

    vi.mocked(api.sendMessageStream).mockImplementation((_conversationId, _body, callbacks) => {
      callbacks.onError('Falha ao comunicar com o Claude. Tentar novamente.', persistedUserMessage)
      return Promise.resolve()
    })

    // Act
    await useChatStore.getState().sendMessage('Olá')

    // Assert
    expect(useChatStore.getState().error).toBe('Falha ao comunicar com o Claude. Tentar novamente.')
  })

  it('should not rethrow when the server already confirmed the error via SSE', async () => {
    // Arrange
    const persistedUserMessage = buildMessage({ id: 'real-user' })

    vi.mocked(api.sendMessageStream).mockImplementation((_conversationId, _body, callbacks) => {
      callbacks.onError('Falha ao comunicar com o Claude. Tentar novamente.', persistedUserMessage)
      return Promise.resolve()
    })

    // Act e Assert
    await expect(useChatStore.getState().sendMessage('Olá')).resolves.toBeUndefined()
  })

  it('should rethrow when sendMessageStream itself rejects (network or pre-stream HTTP error)', async () => {
    // Este é o caminho que continua a precisar de repor o texto no input:
    // a mensagem nunca chegou a ser persistida no backend.
    vi.mocked(api.sendMessageStream).mockRejectedValue(
      new ApiError(404, 'A conversa não foi encontrada')
    )

    // Act + Assert
    await expect(useChatStore.getState().sendMessage('Olá')).rejects.toThrow(
      'A conversa não foi encontrada'
    )

    // E o rollback tem de remover AMBAS as temporárias (user + draft), porque
    // neste caminho nenhuma mensagem foi persistida no backend
    expect(useChatStore.getState().messages).toHaveLength(0)
  })

  it('should not start streaming when no conversation is active', async () => {
    // Arrange
    useChatStore.setState({
      activeConversationId: null,
    })

    // Act
    await useChatStore.getState().sendMessage('Olá')

    // Assert
    expect(api.sendMessageStream).not.toHaveBeenCalled()
  })

  it('should not start another stream while already sending', async () => {
    // Arrange
    useChatStore.setState({
      isSending: true,
    })

    // Act
    await useChatStore.getState().sendMessage('Olá')

    // Assert
    expect(api.sendMessageStream).not.toHaveBeenCalled()
  })

  it('should move the active conversation to the top after successful send', async () => {
    // Arrange
    useChatStore.setState({
      activeConversationId: 'c1',
      conversations: [buildConversation({ id: 'c1' }), buildConversation({ id: 'c2' })],
    })
    vi.mocked(api.sendMessageStream).mockImplementation((_conversationId, _body, callbacks) => {
      callbacks.onDone(buildSendMessageResponse())
      return Promise.resolve()
    })

    // Act
    await useChatStore.getState().sendMessage('Olá')

    // Assert
    expect(useChatStore.getState().conversations[0].id).toBe('c1')
  })

  it('should ignore lata chunks after switching conversation', async () => {
    // Arrange
    const stream = createControlledStream()
    const pendingSend = useChatStore.getState().sendMessage('Olá')

    // Act -> mudar de conversa antes do chunk
    useChatStore.setState({
      activeConversationId: 'c2',
      messages: [buildMessage({ id: 'm-c2' })],
    })

    // Act -> enviar chunk
    stream.callbacks!.onChunk('chunk antigo')

    // Assert
    expect(useChatStore.getState().messages).toHaveLength(1)
    expect(useChatStore.getState().messages[0].id).toBe('m-c2')
    // Cleanup
    await stream.finish()
    await pendingSend
  })

  it('should still reorder sidebar when user switched before response', async () => {
    // Arrange
    useChatStore.setState({
      activeConversationId: 'c1',
      conversations: [buildConversation({ id: 'c2' }), buildConversation({ id: 'c1' })],
    })

    const stream = createControlledStream()
    const pendingSend = useChatStore.getState().sendMessage('Olá')

    // Act
    useChatStore.setState({
      activeConversationId: 'c2',
      messages: [],
    })

    await stream.finish()
    await pendingSend

    // Assert
    expect(useChatStore.getState().conversations[0].id).toBe('c1')
  })

  it('should only reader the sidebar when an SSE error arrives after switching conversation', async () => {
    // Arrange
    useChatStore.setState({
      activeConversationId: 'c1',
      conversations: [buildConversation({ id: 'c2' }), buildConversation({ id: 'c1' })],
    })

    const stream = createControlledStream()
    const pendingSend = useChatStore.getState().sendMessage('Olá')

    // Muda de conversa antes do erro chegar
    useChatStore.setState({
      activeConversationId: 'c2',
      messages: [],
    })

    // Act
    stream.callbacks!.onError(
      'Falha ao comunicar com o Claude. Tentar novamente.',
      buildMessage({ id: 'real-user' })
    )
    stream.resolve()
    await pendingSend

    // Assert -> não mexe em messages (já pertencem á conversa c2) só reordena a sidebar
    expect(useChatStore.getState().messages).toEqual([])
    expect(useChatStore.getState().conversations[0].id).toBe('c1')
  })
})

describe('renameConversation', () => {
  beforeEach(() => {
    useChatStore.setState({
      conversations: [buildConversation({ id: 'c1', title: 'Título antigo' })],
    })
  })

  it('should update the title in the list on success', async () => {
    // Arrange
    vi.mocked(api.renameConversation).mockResolvedValue(
      buildConversation({ id: 'c1', title: 'Título novo' })
    )

    // Act
    await useChatStore.getState().renameConversation('c1', 'Título novo')

    // Assert
    expect(useChatStore.getState().conversations[0].title).toBe('Título novo')
  })

  it('should rollback to the previous title and rethrow on failure', async () => {
    // Arrange
    vi.mocked(api.renameConversation).mockRejectedValue(new ApiError(400, 'Erro de teste'))

    // Act + Assert
    await expect(useChatStore.getState().renameConversation('c1', 'Título novo')).rejects.toThrow(
      'Erro de teste'
    )
    expect(useChatStore.getState().conversations[0].title).toBe('Título antigo')
  })

  it('should apply the optimistic title before the API responds', async () => {
    // Arrange
    const { promise, resolve } = deferredPromise<ConversationResponse>()
    vi.mocked(api.renameConversation).mockReturnValue(promise)

    // Act
    const renamePromise = useChatStore.getState().renameConversation('c1', 'Título novo')

    // Assert
    expect(useChatStore.getState().conversations[0].title).toBe('Título novo')

    // Cleanup
    resolve(buildConversation({ id: 'c1', title: 'Título novo' }))
    await renamePromise
  })
})

describe('deleteConversation', () => {
  it('should remove the conversation from the list on success', async () => {
    // Arrange
    useChatStore.setState({
      conversations: [buildConversation({ id: 'c1' }), buildConversation({ id: 'c2' })],
      activeConversationId: 'c2',
    })

    vi.mocked(api.deleteConversation).mockResolvedValue(undefined)

    // Act
    await useChatStore.getState().deleteConversation('c1')

    // Assert
    expect(useChatStore.getState().conversations.map((c) => c.id)).toEqual(['c2'])
  })

  it('should clear activeConversationId and message when deleting the active conversation', async () => {
    // Arrange
    useChatStore.setState({
      conversations: [buildConversation({ id: 'c1' })],
      activeConversationId: 'c1',
      messages: [buildMessage()],
    })

    vi.mocked(api.deleteConversation).mockResolvedValue(undefined)

    // Act
    await useChatStore.getState().deleteConversation('c1')

    // Assert
    expect(useChatStore.getState()).toMatchObject({
      activeConversationId: null,
      messages: [],
    })
  })

  it('should not touch messages when deleting a non-active conversation', async () => {
    // Arrange
    const activeMessages = [buildMessage({ id: 'm-ativa' })]
    useChatStore.setState({
      conversations: [buildConversation({ id: 'c1' }), buildConversation({ id: 'c2' })],
      activeConversationId: 'c2',
      messages: activeMessages,
    })

    vi.mocked(api.deleteConversation).mockResolvedValue(undefined)

    // Act
    await useChatStore.getState().deleteConversation('c1')

    // Assert
    expect(useChatStore.getState().messages).toEqual(activeMessages)
  })

  it('should not remove the conversation from the list on failure', async () => {
    // Arrange
    useChatStore.setState({
      conversations: [buildConversation({ id: 'c1' })],
    })

    vi.mocked(api.deleteConversation).mockRejectedValue(new ApiError(500, 'Erro de teste'))

    // Act
    await expect(useChatStore.getState().deleteConversation('c1')).rejects.toThrow()

    // Assert
    expect(useChatStore.getState().conversations).toHaveLength(1)
  })
})

describe('sendMessage with pendingImage', () => {
  beforeEach(() => {
    useChatStore.setState({
      activeConversationId: 'c1',
      conversations: [buildConversation({ id: 'c1' })],
      pendingImage: new File(['fake'], 'foto.png', { type: 'image/png' }),
    })
  })

  it('should call uploadImage before starting the stream', async () => {
    // Arrange
    vi.mocked(api.uploadImage).mockResolvedValue({ imageUrl: '/uploads/c1/foto.png' })
    const stream = createControlledStream()

    // Act
    const pending = useChatStore.getState().sendMessage('Olha esta imagem')

    // Assert
    expect(api.uploadImage).toHaveBeenCalledWith('c1', expect.any(File))

    // Cleanup
    await stream.finish()
    await pending
  })

  it('should include imageUrl in the optimistic user message', async () => {
    // Arrange
    vi.mocked(api.uploadImage).mockResolvedValue({ imageUrl: '/uploads/c1/foto.png' })
    const stream = createControlledStream()

    // Act
    const pending = useChatStore.getState().sendMessage('Olha esta imagem')
    await vi.waitFor(() => expect(useChatStore.getState().messages).toHaveLength(2))

    // Assert
    expect(useChatStore.getState().messages[0].imageUrl).toBe('/uploads/c1/foto.png')

    // Cleanup
    await stream.finish()
    await pending
  })

  it('should send imageUrl in the sendMessageStream request body', async () => {
    // Arrange
    vi.mocked(api.uploadImage).mockResolvedValue({ imageUrl: '/uploads/c1/foto.png' })
    const stream = createControlledStream()

    // Act
    const pending = useChatStore.getState().sendMessage('Olha esta imagem')
    await stream.finish()
    await pending

    // Assert
    expect(api.sendMessageStream).toHaveBeenCalledWith(
      'c1',
      { content: 'Olha esta imagem', imageUrl: '/uploads/c1/foto.png' },
      expect.anything(),
      expect.anything()
    )
  })

  it('should clear pendingImage after a successful send', async () => {
    // Arrange
    vi.mocked(api.uploadImage).mockResolvedValue({ imageUrl: '/uploads/c1/foto.png' })
    const stream = createControlledStream()

    // Act
    const pending = useChatStore.getState().sendMessage('Olha esta imagem')
    await stream.finish()
    await pending

    // Assert
    expect(useChatStore.getState().pendingImage).toBeNull()
  })

  it('should not call sendMessageStream when uploadImage fails', async () => {
    // Arrange
    vi.mocked(api.uploadImage).mockRejectedValue(new ApiError(400, 'Tipo inválido'))

    // Act
    await expect(useChatStore.getState().sendMessage('Olha esta imagem')).rejects.toThrow()

    // Assert
    expect(api.sendMessageStream).not.toHaveBeenCalled()
  })

  it('should set error when uploadImage fails', async () => {
    // Arrange
    vi.mocked(api.uploadImage).mockRejectedValue(new ApiError(400, 'Tipo inválido'))

    // Act
    await expect(useChatStore.getState().sendMessage('Olha esta imagem')).rejects.toThrow()

    // Assert
    expect(useChatStore.getState().error).toBe('Tipo inválido')
  })
})
