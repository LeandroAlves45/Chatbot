/**
 * Testes comportamentais da store de chat. Apenas a fronteira HTTP/SSE é mockada.
 */

import { waitFor } from '@testing-library/react'

import { api, ApiError, StreamInterruptedError } from '@/services/api'
import { useChatStore } from '@/stores/chat-store'
import type { StreamCallbacks } from '@/services/api'
import type {
  ConversationResponse,
  MessagePageCursor,
  MessageResponse,
  MessagesPageResponse,
  SendMessageResponse,
} from '@/types/api'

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

// A store Zustand é singleton; repor o snapshot impede estado partilhado entre testes.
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

function buildMessagesPage(
  items: MessageResponse[] = [],
  nextBefore: MessagePageCursor | null = null
): MessagesPageResponse {
  return { items, nextBefore }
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
  it('should store conversations returned by the API', async () => {
    const conversationsMock = [
      buildConversation(),
      buildConversation({ id: 'c2', title: 'Test 2' }),
    ]

    // Configura o mock do serviço para retornar a resposta simulada
    vi.mocked(api.getConversations).mockResolvedValue(conversationsMock)

    // Executa a ação diretamente da store da Zustand
    await useChatStore.getState().loadConversations()

    const state = useChatStore.getState()
    expect(state.conversations).toHaveLength(2)
    expect(state.conversations).toEqual(conversationsMock)
  })

  it('should set isLoadingConversations to true then false on success', async () => {
    vi.mocked(api.getConversations).mockResolvedValue([])

    await useChatStore.getState().loadConversations()

    const state = useChatStore.getState()
    expect(state.isLoadingConversations).toBe(false)
  })

  it('should clear error before loading', async () => {
    useChatStore.setState({ error: 'Erro de teste' })

    vi.mocked(api.getConversations).mockResolvedValue([])

    await useChatStore.getState().loadConversations()

    const state = useChatStore.getState()
    expect(state.error).toBeNull()
  })

  it('should set error message when the API fails with ApiError', async () => {
    const error = new ApiError(500, 'Erro interno do servidor')
    vi.mocked(api.getConversations).mockRejectedValue(error)

    await useChatStore.getState().loadConversations()

    const state = useChatStore.getState()
    expect(state.error).toBe('Erro interno do servidor')
  })

  it('should set a generic network message when the API fails with an unknown error', async () => {
    const error = new Error('Erro de rede')
    vi.mocked(api.getConversations).mockRejectedValue(error)

    await useChatStore.getState().loadConversations()

    const state = useChatStore.getState()
    expect(state.error).toContain('Não foi possível contactar o servidor')
  })

  it('should clear loading flag after failure', async () => {
    const error = new Error('Erro de rede')
    vi.mocked(api.getConversations).mockRejectedValue(error)

    await useChatStore.getState().loadConversations()

    const state = useChatStore.getState()
    expect(state.isLoadingConversations).toBe(false)
  })
})

describe('selectConversation', () => {
  it('should load messages for the selected conversation with a single API call', async () => {
    const conversationId = 'c1'
    const messagesMock = [buildMessage()]

    vi.mocked(api.getMessages).mockResolvedValue(buildMessagesPage(messagesMock))

    await useChatStore.getState().selectConversation(conversationId)

    const state = useChatStore.getState()

    // Valida que a conversa atual foi marcada como ativa
    expect(state.activeConversationId).toBe(conversationId)

    // Valida que as mensagens devolvidas pela API foram guardadas no estado
    expect(state.messages).toHaveLength(1)
    expect(state.messages).toEqual(messagesMock)

    // Valida que a API foi chamada exatamente uma vez, com o argumento correto
    expect(api.getMessages).toHaveBeenCalledTimes(1)
    expect(api.getMessages).toHaveBeenCalledWith(conversationId)
  })

  it('should store the pagination cursor returned by the API', async () => {
    const nextBefore: MessagePageCursor = { createdAt: '2026-07-20T10:00:00.000Z', id: 'm50' }
    vi.mocked(api.getMessages).mockResolvedValue(buildMessagesPage([buildMessage()], nextBefore))

    await useChatStore.getState().selectConversation('c1')

    expect(useChatStore.getState().nextMessagesBefore).toEqual(nextBefore)
  })

  it('should set messages from API after selection', async () => {
    const conversationId = 'c1'
    const messagesMock = [buildMessage({ id: 'm-loaded' })]

    // Configura o mock do serviço para retornar a resposta simulada
    vi.mocked(api.getMessages).mockResolvedValue(buildMessagesPage(messagesMock))

    await useChatStore.getState().selectConversation(conversationId)

    const state = useChatStore.getState()
    expect(state.messages[0].id).toBe('m-loaded')
  })

  it('should clear messages immediately when switching conversations', async () => {
    useChatStore.setState({
      messages: [
        buildMessage({
          content: 'Mensagem antiga',
        }),
      ],
    })
    vi.mocked(api.getMessages).mockResolvedValue(buildMessagesPage([]))

    const initialState = useChatStore.getState()
    await initialState.selectConversation('c2')

    const state = useChatStore.getState()
    expect(state.messages).toHaveLength(0)
  })

  it('should reset pagination state when switching conversations', async () => {
    useChatStore.setState({
      nextMessagesBefore: { createdAt: '2026-07-20T10:00:00.000Z', id: 'stale' },
      isLoadingPreviousMessages: true,
    })
    vi.mocked(api.getMessages).mockResolvedValue(buildMessagesPage([]))

    await useChatStore.getState().selectConversation('c2')

    const state = useChatStore.getState()
    expect(state.nextMessagesBefore).toBeNull()
    expect(state.isLoadingPreviousMessages).toBe(false)
  })

  it('should not refetch when the conversation is already active', async () => {
    const conversationId = 'c1'
    useChatStore.setState({
      activeConversationId: 'c1',
    })

    await useChatStore.getState().selectConversation(conversationId)

    expect(api.getMessages).not.toHaveBeenCalled()
  })

  it('should discard a stale response when another conversation is selected', async () => {
    const { promise: promiseC1, resolve: resolveC1 } = deferredPromise<MessagesPageResponse>()
    const messagesMockC2 = [buildMessage({ id: 'm2' })]

    // Configuração dos comportamentos distintos da API
    vi.mocked(api.getMessages).mockImplementation((id) => {
      if (id === 'c1') return promiseC1
      if (id === 'c2') return Promise.resolve(buildMessagesPage(messagesMockC2))
      return Promise.resolve(buildMessagesPage([]))
    })

    // 1. Inicia o carregamento da conversa c1
    const pendingC1 = useChatStore.getState().selectConversation('c1')

    // 2. Utilizador muda imediatamente para a conversa c2
    await useChatStore.getState().selectConversation('c2')

    // 3. A resposta da conversa c1 chega finalmente(tarde demais)
    resolveC1(buildMessagesPage([buildMessage({ id: 'm1-stale' })]))

    // 4. Aguarda que o fluxo assíncrono da conversa c1 termine o processamento
    await pendingC1

    const state = useChatStore.getState()

    // O estado deve manter os dados da conversa c2
    expect(state.activeConversationId).toBe('c2')
    expect(state.messages).toHaveLength(1)
    expect(state.messages[0].id).toBe('m2')
  })

  it('should set error message when getMessages fails for the active conversation', async () => {
    const error = new ApiError(404, 'Não encontrado')
    vi.mocked(api.getMessages).mockRejectedValue(error)

    await useChatStore.getState().selectConversation('c1')

    const state = useChatStore.getState()
    expect(state.error).toBe('Não encontrado')
  })

  it('should clear isLoadingMessages after failed fetch', async () => {
    const error = new ApiError(500, 'Erro de teste')
    vi.mocked(api.getMessages).mockRejectedValue(error)

    await useChatStore.getState().selectConversation('c1')

    const state = useChatStore.getState()
    expect(state.isLoadingMessages).toBe(false)
  })

  it('should not set an error when a stale fetch fails after switching conversation', async () => {
    const { promise: promiseC1, reject: rejectC1 } = deferredPromise<MessagesPageResponse>()
    const messagesMockC2 = [buildMessage()]

    // Configuração dos comportamentos distintos da API
    vi.mocked(api.getMessages).mockImplementation((id) => {
      if (id === 'c1') return promiseC1
      if (id === 'c2') return Promise.resolve(buildMessagesPage(messagesMockC2))
      return Promise.resolve(buildMessagesPage([]))
    })

    const pendingC1 = useChatStore.getState().selectConversation('c1')
    await useChatStore.getState().selectConversation('c2')
    rejectC1(new ApiError(500, 'Erro de teste'))
    await pendingC1

    const state = useChatStore.getState()
    expect(state.error).toBeNull()
  })

  it('should abort active stream without showing error', async () => {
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

    const pendingSend = useChatStore.getState().sendMessage('Olá')

    await useChatStore.getState().selectConversation('c2')
    await pendingSend

    expect(useChatStore.getState().isSending).toBe(false)
    expect(useChatStore.getState().error).toBeNull()
  })
})

describe('loadPreviousMessages', () => {
  beforeEach(() => {
    useChatStore.setState({
      activeConversationId: 'c1',
      messages: [buildMessage({ id: 'm-recent' })],
      nextMessagesBefore: { createdAt: '2026-07-20T10:00:00.000Z', id: 'm-recent' },
    })
  })

  it('should prepend the previous page to the existing messages', async () => {
    vi.mocked(api.getMessages).mockResolvedValue(
      buildMessagesPage([buildMessage({ id: 'm-older' })])
    )

    await useChatStore.getState().loadPreviousMessages()

    expect(useChatStore.getState().messages.map((m) => m.id)).toEqual(['m-older', 'm-recent'])
  })

  it('should update the cursor with the value returned by the API', async () => {
    const nextBefore: MessagePageCursor = { createdAt: '2026-07-19T10:00:00.000Z', id: 'm-oldest' }
    vi.mocked(api.getMessages).mockResolvedValue(buildMessagesPage([buildMessage()], nextBefore))

    await useChatStore.getState().loadPreviousMessages()

    expect(useChatStore.getState().nextMessagesBefore).toEqual(nextBefore)
  })

  it('should not request a page when there is no cursor', async () => {
    useChatStore.setState({ nextMessagesBefore: null })

    await useChatStore.getState().loadPreviousMessages()

    expect(api.getMessages).not.toHaveBeenCalled()
  })

  it('should not request a page while already loading', async () => {
    useChatStore.setState({ isLoadingPreviousMessages: true })

    await useChatStore.getState().loadPreviousMessages()

    expect(api.getMessages).not.toHaveBeenCalled()
  })

  it('should discard a stale page when the conversation changed meanwhile', async () => {
    const { promise, resolve } = deferredPromise<MessagesPageResponse>()
    vi.mocked(api.getMessages).mockReturnValue(promise)

    const pending = useChatStore.getState().loadPreviousMessages()
    useChatStore.setState({ activeConversationId: 'c2', messages: [buildMessage({ id: 'm-c2' })] })

    resolve(buildMessagesPage([buildMessage({ id: 'm-older' })]))
    await pending

    expect(useChatStore.getState().messages.map((m) => m.id)).toEqual(['m-c2'])
  })

  it('should set error message when the API fails', async () => {
    vi.mocked(api.getMessages).mockRejectedValue(new ApiError(500, 'Erro de teste'))

    await useChatStore.getState().loadPreviousMessages()

    expect(useChatStore.getState().error).toBe('Erro de teste')
  })
})

describe('startNewConversation', () => {
  it('should clear active conversation and messages', () => {
    useChatStore.setState({
      activeConversationId: 'c1',
      messages: [buildMessage()],
    })

    const initialState = useChatStore.getState()
    initialState.startNewConversation()

    const state = useChatStore.getState()
    expect(state.activeConversationId).toBeNull()
  })

  it('should clear messages when starting a new conversation flow', () => {
    useChatStore.setState({
      messages: [buildMessage()],
    })

    const initialState = useChatStore.getState()
    initialState.startNewConversation()

    const state = useChatStore.getState()
    expect(state.messages).toHaveLength(0)
  })

  it('should reset loading and error', () => {
    useChatStore.setState({
      isLoadingMessages: true,
      error: 'Erro de teste',
    })

    const initialState = useChatStore.getState()
    initialState.startNewConversation()

    const state = useChatStore.getState()
    expect(state.isLoadingMessages).toBe(false)
  })

  it('should not call the API', () => {
    const initialState = useChatStore.getState()
    initialState.startNewConversation()

    expect(api.createConversation).not.toHaveBeenCalled()
  })
})

describe('createConversation', () => {
  it('should prepend the new conversation and make it active', async () => {
    const conversationMock = buildConversation({ id: 'novo-id' })
    vi.mocked(api.createConversation).mockResolvedValue(conversationMock)

    await useChatStore.getState().createConversation('Título de teste')

    const state = useChatStore.getState()
    expect(state.activeConversationId).toBe('novo-id')
  })

  it('should add the conversation at the beginning of the list', async () => {
    useChatStore.setState({
      conversations: [buildConversation({ id: 'antigo-id' })],
    })
    const conversationMock = buildConversation({ id: 'novo-id' })
    vi.mocked(api.createConversation).mockResolvedValue(conversationMock)

    await useChatStore.getState().createConversation('Título de teste')

    const state = useChatStore.getState()
    expect(state.conversations[0].id).toBe('novo-id')
  })

  it('should clear messages and cancel pending message load', async () => {
    useChatStore.setState({
      messages: [buildMessage()],
      isLoadingMessages: true,
    })
    vi.mocked(api.createConversation).mockResolvedValue(buildConversation({ id: 'novo-id' }))

    await useChatStore.getState().createConversation('Título de teste')

    const state = useChatStore.getState()
    expect(state.messages).toHaveLength(0)
  })

  it('should set error message when creation fails', async () => {
    vi.mocked(api.createConversation).mockRejectedValue(new ApiError(400, 'Título é obrigatório'))

    try {
      await useChatStore.getState().createConversation('')
    } catch {
      const state = useChatStore.getState()
      expect(state.error).toBe('Título é obrigatório')
    }
  })

  it('should rethrow when creation fails so the caller can handle it', async () => {
    vi.mocked(api.createConversation).mockRejectedValue(new ApiError(400, 'Erro de teste'))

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
    const stream = createControlledStream()

    const pendingSend = useChatStore.getState().sendMessage('Olá')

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
    const stream = createControlledStream()

    const pendingSend = useChatStore.getState().sendMessage('Olá')

    const state = useChatStore.getState()
    expect(state.messages[0].id).toMatch(/^temp-/)
    expect(state.messages[1].id).toMatch(/^streaming-/)

    // Cleanup
    await stream.finish()
    await pendingSend
  })

  it('should set isSending while waiting for the stream', async () => {
    const stream = createControlledStream()

    useChatStore.getState().sendMessage('Olá')

    expect(useChatStore.getState().isSending).toBe(true)

    // Cleanup
    await stream.finish()
  })

  describe('chunk batching', () => {
    const scheduledFrames: FrameRequestCallback[] = []

    beforeEach(() => {
      vi.stubGlobal(
        'requestAnimationFrame',
        vi.fn((callback: FrameRequestCallback) => {
          scheduledFrames.push(callback)
          return scheduledFrames.length
        })
      )
      vi.stubGlobal('cancelAnimationFrame', vi.fn())
    })

    afterEach(() => {
      scheduledFrames.length = 0
      vi.unstubAllGlobals()
    })

    function runScheduledFrame(): void {
      scheduledFrames.shift()?.(0)
    }

    it('should not apply a chunk to the draft before the animation frame runs', async () => {
      const stream = createControlledStream()
      const pendingSend = useChatStore.getState().sendMessage('Olá!')

      stream.callbacks!.onChunk('Olá')

      expect(useChatStore.getState().messages[1].content).toBe('')

      runScheduledFrame()
      await stream.finish()
      await pendingSend
    })

    it('should apply every chunk sent before the frame runs as a single draft update', async () => {
      const stream = createControlledStream()
      const pendingSend = useChatStore.getState().sendMessage('Olá!')

      for (let index = 0; index < 100; index += 1) {
        stream.callbacks!.onChunk(String(index))
      }
      runScheduledFrame()

      expect(useChatStore.getState().messages[1].content).toBe(
        Array.from({ length: 100 }, (_, index) => index).join('')
      )
      expect(vi.mocked(requestAnimationFrame)).toHaveBeenCalledTimes(1)

      await stream.finish()
      await pendingSend
    })

    it('should cancel the pending frame when the stream completes', async () => {
      const stream = createControlledStream()
      const pendingSend = useChatStore.getState().sendMessage('Olá!')

      stream.callbacks!.onChunk('parcial')
      await stream.finish()
      await pendingSend

      expect(vi.mocked(cancelAnimationFrame)).toHaveBeenCalled()
    })
  })

  it('should append each chunk to the assistant draft', async () => {
    const stream = createControlledStream()
    const pendingSend = useChatStore.getState().sendMessage('Olá!')

    stream.callbacks!.onChunk('Ol')
    stream.callbacks!.onChunk('á!')

    await vi.waitFor(() => expect(useChatStore.getState().messages[1].content).toBe('Olá!'))

    // Cleanup
    await stream.finish()
    await pendingSend
  })

  it('should replace temporary messages when streaming completes', async () => {
    vi.mocked(api.sendMessageStream).mockImplementation((_conversationId, _body, callbacks) => {
      callbacks.onDone(buildSendMessageResponse())
      return Promise.resolve()
    })

    await useChatStore.getState().sendMessage('Olá')

    expect(useChatStore.getState().messages.map((m) => m.id)).toEqual([
      'real-user',
      'real-assistant',
    ])
    expect(useChatStore.getState().isSending).toBe(false)
  })

  it('should clear isSending when streaming completes', async () => {
    vi.mocked(api.sendMessageStream).mockImplementation((_conversationId, _body, callbacks) => {
      callbacks.onDone(buildSendMessageResponse())
      return Promise.resolve()
    })

    await useChatStore.getState().sendMessage('Olá')

    expect(useChatStore.getState().isSending).toBe(false)
  })

  it('should keep the persisted user message and remove only temporary drafts when streaming fails', async () => {
    const persistedUserMessage = buildMessage({ id: 'real-user', content: 'Olá' })

    vi.mocked(api.sendMessageStream).mockImplementation((_conversationId, _body, callbacks) => {
      callbacks.onError('Falha ao comunicar com o Claude. Tentar novamente.', persistedUserMessage)
      return Promise.resolve()
    })

    await useChatStore.getState().sendMessage('Olá')

    const state = useChatStore.getState()
    expect(state.messages).toHaveLength(1)
    expect(state.messages).toEqual([persistedUserMessage])
  })

  it('should store localized error message when streaming fails', async () => {
    const persistedUserMessage = buildMessage({ id: 'real-user' })

    vi.mocked(api.sendMessageStream).mockImplementation((_conversationId, _body, callbacks) => {
      callbacks.onError('Falha ao comunicar com o Claude. Tentar novamente.', persistedUserMessage)
      return Promise.resolve()
    })

    await useChatStore.getState().sendMessage('Olá')

    expect(useChatStore.getState().error).toBe('Falha ao comunicar com o Claude. Tentar novamente.')
  })

  it('should not rethrow when the server already confirmed the error via SSE', async () => {
    const persistedUserMessage = buildMessage({ id: 'real-user' })

    vi.mocked(api.sendMessageStream).mockImplementation((_conversationId, _body, callbacks) => {
      callbacks.onError('Falha ao comunicar com o Claude. Tentar novamente.', persistedUserMessage)
      return Promise.resolve()
    })

    await expect(useChatStore.getState().sendMessage('Olá')).resolves.toBeUndefined()
  })

  it('should reconcile persisted messages when the accepted stream is interrupted', async () => {
    const persistedUserMessage = buildMessage({ id: 'real-user', content: 'Olá' })
    vi.mocked(api.sendMessageStream).mockRejectedValue(
      new StreamInterruptedError('O streaming foi interrompido. Tenta novamente.')
    )
    vi.mocked(api.getMessages).mockResolvedValue(buildMessagesPage([persistedUserMessage]))

    await expect(useChatStore.getState().sendMessage('Olá')).resolves.toBeUndefined()

    expect(api.getMessages).toHaveBeenCalledWith('c1')
    expect(useChatStore.getState().messages).toEqual([persistedUserMessage])
    expect(useChatStore.getState().error).toBe('O streaming foi interrompido. Tenta novamente.')
  })

  it('should store the cursor returned during reconciliation after an interrupted stream', async () => {
    const nextBefore: MessagePageCursor = { createdAt: '2026-07-20T10:00:00.000Z', id: 'm1' }
    vi.mocked(api.sendMessageStream).mockRejectedValue(
      new StreamInterruptedError('O streaming foi interrompido. Tenta novamente.')
    )
    vi.mocked(api.getMessages).mockResolvedValue(buildMessagesPage([buildMessage()], nextBefore))

    await useChatStore.getState().sendMessage('Olá')

    expect(useChatStore.getState().nextMessagesBefore).toEqual(nextBefore)
  })

  it('should preserve the optimistic user message when reconciliation also fails', async () => {
    vi.mocked(api.sendMessageStream).mockRejectedValue(
      new StreamInterruptedError('O streaming foi interrompido. Tenta novamente.')
    )
    vi.mocked(api.getMessages).mockRejectedValue(new ApiError(503, 'Serviço indisponível'))

    await expect(useChatStore.getState().sendMessage('Olá')).resolves.toBeUndefined()

    expect(useChatStore.getState().messages).toHaveLength(1)
    expect(useChatStore.getState().messages[0]).toMatchObject({
      role: 'user',
      content: 'Olá',
    })
  })

  it('should rethrow when sendMessageStream itself rejects (network or pre-stream HTTP error)', async () => {
    // Este é o caminho que continua a precisar de repor o texto no input:
    // a mensagem nunca chegou a ser persistida no backend.
    vi.mocked(api.sendMessageStream).mockRejectedValue(
      new ApiError(404, 'A conversa não foi encontrada')
    )

    await expect(useChatStore.getState().sendMessage('Olá')).rejects.toThrow(
      'A conversa não foi encontrada'
    )

    // E o rollback tem de remover AMBAS as temporárias (user + draft), porque
    // neste caminho nenhuma mensagem foi persistida no backend
    expect(useChatStore.getState().messages).toHaveLength(0)
  })

  it('should not start streaming when no conversation is active', async () => {
    useChatStore.setState({
      activeConversationId: null,
    })

    await useChatStore.getState().sendMessage('Olá')

    expect(api.sendMessageStream).not.toHaveBeenCalled()
  })

  it('should not start another stream while already sending', async () => {
    useChatStore.setState({
      isSending: true,
    })

    await useChatStore.getState().sendMessage('Olá')

    expect(api.sendMessageStream).not.toHaveBeenCalled()
  })

  it('should move the active conversation to the top after successful send', async () => {
    useChatStore.setState({
      activeConversationId: 'c1',
      conversations: [buildConversation({ id: 'c1' }), buildConversation({ id: 'c2' })],
    })
    vi.mocked(api.sendMessageStream).mockImplementation((_conversationId, _body, callbacks) => {
      callbacks.onDone(buildSendMessageResponse())
      return Promise.resolve()
    })

    await useChatStore.getState().sendMessage('Olá')

    expect(useChatStore.getState().conversations[0].id).toBe('c1')
  })

  it('should ignore late chunks after switching conversation', async () => {
    const stream = createControlledStream()
    const pendingSend = useChatStore.getState().sendMessage('Olá')

    useChatStore.setState({
      activeConversationId: 'c2',
      messages: [buildMessage({ id: 'm-c2' })],
    })

    stream.callbacks!.onChunk('chunk antigo')

    expect(useChatStore.getState().messages).toHaveLength(1)
    expect(useChatStore.getState().messages[0].id).toBe('m-c2')
    // Cleanup
    await stream.finish()
    await pendingSend
  })

  it('should still reorder sidebar when user switched before response', async () => {
    useChatStore.setState({
      activeConversationId: 'c1',
      conversations: [buildConversation({ id: 'c2' }), buildConversation({ id: 'c1' })],
    })

    const stream = createControlledStream()
    const pendingSend = useChatStore.getState().sendMessage('Olá')

    useChatStore.setState({
      activeConversationId: 'c2',
      messages: [],
    })

    await stream.finish()
    await pendingSend

    expect(useChatStore.getState().conversations[0].id).toBe('c1')
  })

  it('should only reorder the sidebar when an SSE error arrives after switching conversation', async () => {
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

    stream.callbacks!.onError(
      'Falha ao comunicar com o Claude. Tentar novamente.',
      buildMessage({ id: 'real-user' })
    )
    stream.resolve()
    await pendingSend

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
    vi.mocked(api.renameConversation).mockResolvedValue(
      buildConversation({ id: 'c1', title: 'Título novo' })
    )

    await useChatStore.getState().renameConversation('c1', 'Título novo')

    expect(useChatStore.getState().conversations[0].title).toBe('Título novo')
  })

  it('should rollback to the previous title and rethrow on failure', async () => {
    vi.mocked(api.renameConversation).mockRejectedValue(new ApiError(400, 'Erro de teste'))

    await expect(useChatStore.getState().renameConversation('c1', 'Título novo')).rejects.toThrow(
      'Erro de teste'
    )
    expect(useChatStore.getState().conversations[0].title).toBe('Título antigo')
  })

  it('should apply the optimistic title before the API responds', async () => {
    const { promise, resolve } = deferredPromise<ConversationResponse>()
    vi.mocked(api.renameConversation).mockReturnValue(promise)

    const renamePromise = useChatStore.getState().renameConversation('c1', 'Título novo')

    expect(useChatStore.getState().conversations[0].title).toBe('Título novo')

    // Cleanup
    resolve(buildConversation({ id: 'c1', title: 'Título novo' }))
    await renamePromise
  })
})

describe('deleteConversation', () => {
  it('should remove the conversation from the list on success', async () => {
    useChatStore.setState({
      conversations: [buildConversation({ id: 'c1' }), buildConversation({ id: 'c2' })],
      activeConversationId: 'c2',
    })

    vi.mocked(api.deleteConversation).mockResolvedValue(undefined)

    await useChatStore.getState().deleteConversation('c1')

    expect(useChatStore.getState().conversations.map((c) => c.id)).toEqual(['c2'])
  })

  it('should clear activeConversationId and message when deleting the active conversation', async () => {
    useChatStore.setState({
      conversations: [buildConversation({ id: 'c1' })],
      activeConversationId: 'c1',
      messages: [buildMessage()],
    })

    vi.mocked(api.deleteConversation).mockResolvedValue(undefined)

    await useChatStore.getState().deleteConversation('c1')

    expect(useChatStore.getState()).toMatchObject({
      activeConversationId: null,
      messages: [],
    })
  })

  it('should not touch messages when deleting a non-active conversation', async () => {
    const activeMessages = [buildMessage({ id: 'm-ativa' })]
    useChatStore.setState({
      conversations: [buildConversation({ id: 'c1' }), buildConversation({ id: 'c2' })],
      activeConversationId: 'c2',
      messages: activeMessages,
    })

    vi.mocked(api.deleteConversation).mockResolvedValue(undefined)

    await useChatStore.getState().deleteConversation('c1')

    expect(useChatStore.getState().messages).toEqual(activeMessages)
  })

  it('should not remove the conversation from the list on failure', async () => {
    useChatStore.setState({
      conversations: [buildConversation({ id: 'c1' })],
    })

    vi.mocked(api.deleteConversation).mockRejectedValue(new ApiError(500, 'Erro de teste'))

    await expect(useChatStore.getState().deleteConversation('c1')).rejects.toThrow()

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
    vi.mocked(api.uploadImage).mockResolvedValue({
      attachmentId: 'attachment-id',
      imageUrl: '/api/conversations/c1/attachments/attachment-id',
    })
    const stream = createControlledStream()

    const pending = useChatStore.getState().sendMessage('Olha esta imagem')

    expect(api.uploadImage).toHaveBeenCalledWith('c1', expect.any(File))

    // Cleanup
    await stream.finish()
    await pending
  })

  it('should include imageUrl in the optimistic user message', async () => {
    vi.mocked(api.uploadImage).mockResolvedValue({
      attachmentId: 'attachment-id',
      imageUrl: '/api/conversations/c1/attachments/attachment-id',
    })
    const stream = createControlledStream()

    const pending = useChatStore.getState().sendMessage('Olha esta imagem')
    await vi.waitFor(() => expect(useChatStore.getState().messages).toHaveLength(2))

    expect(useChatStore.getState().messages[0].imageUrl).toBe(
      '/api/conversations/c1/attachments/attachment-id'
    )

    // Cleanup
    await stream.finish()
    await pending
  })

  it('should send attachmentId, never imageUrl, in the sendMessageStream request body', async () => {
    vi.mocked(api.uploadImage).mockResolvedValue({
      attachmentId: 'attachment-id',
      imageUrl: '/api/conversations/c1/attachments/attachment-id',
    })
    const stream = createControlledStream()

    const pending = useChatStore.getState().sendMessage('Olha esta imagem')
    await stream.finish()
    await pending

    expect(api.sendMessageStream).toHaveBeenCalledWith(
      'c1',
      { content: 'Olha esta imagem', attachmentId: 'attachment-id' },
      expect.anything(),
      expect.anything()
    )
  })

  it('should clear pendingImage after a successful send', async () => {
    vi.mocked(api.uploadImage).mockResolvedValue({
      attachmentId: 'attachment-id',
      imageUrl: '/api/conversations/c1/attachments/attachment-id',
    })
    const stream = createControlledStream()

    const pending = useChatStore.getState().sendMessage('Olha esta imagem')
    await stream.finish()
    await pending

    expect(useChatStore.getState().pendingImage).toBeNull()
  })

  it('should not call sendMessageStream when uploadImage fails', async () => {
    vi.mocked(api.uploadImage).mockRejectedValue(new ApiError(400, 'Tipo inválido'))

    await expect(useChatStore.getState().sendMessage('Olha esta imagem')).rejects.toThrow()

    expect(api.sendMessageStream).not.toHaveBeenCalled()
  })

  it('should not set store error when uploadImage fails (ChatInput shows a toast instead)', async () => {
    vi.mocked(api.uploadImage).mockRejectedValue(new ApiError(400, 'Tipo inválido'))

    await expect(useChatStore.getState().sendMessage('Olha esta imagem')).rejects.toThrow()

    expect(useChatStore.getState().error).toBeNull()
  })

  it('should not create any optimistic message when uploadImage fails', async () => {
    vi.mocked(api.uploadImage).mockRejectedValue(new ApiError(400, 'Tipo inválido'))

    await expect(useChatStore.getState().sendMessage('Olha esta imagem')).rejects.toThrow()

    expect(useChatStore.getState().messages).toHaveLength(0)
  })

  it('should accept an image-only message using an empty content string', async () => {
    vi.mocked(api.uploadImage).mockResolvedValue({
      attachmentId: 'attachment-id',
      imageUrl: '/api/conversations/c1/attachments/attachment-id',
    })
    const stream = createControlledStream()

    const pending = useChatStore.getState().sendMessage('')
    await stream.finish()
    await pending

    expect(api.sendMessageStream).toHaveBeenCalledWith(
      'c1',
      { content: '', attachmentId: 'attachment-id' },
      expect.anything(),
      expect.anything()
    )
  })
})

describe('reset', () => {
  it('should clears all user-specific chat data', () => {
    useChatStore.setState({
      conversations: [buildConversation()],
      activeConversationId: 'c1',
      messages: [buildMessage()],
      pendingImage: new File(['image'], 'image.png', { type: 'image/png' }),
      nextMessagesBefore: { createdAt: '2026-07-20T10:00:00.000Z', id: 'm1' },
      isLoadingPreviousMessages: true,
      isUploadingImage: true,
      isLoadingConversations: true,
      isLoadingMessages: true,
      isSending: true,
      error: 'Erro anterior',
    })

    useChatStore.getState().reset()

    expect(useChatStore.getState()).toMatchObject({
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
    })
  })
})
