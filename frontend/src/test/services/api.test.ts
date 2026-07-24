/**
 * Testes da camada de acesso HTTP/SSE.
 * Verificam o comportamento público de sendMessageStream:
 * parsing incremental, eventos terminais, tradução de erros e distinção
 * entre rejeição anterior à aceitação e interrupção posterior.
 * A única fronteira mockada é global.fetch.
 */

import {
  ApiError,
  getConversations,
  getMessages,
  fetchPrivateImage,
  StreamInterruptedError,
  deleteConversation,
  renameConversation,
  sendMessageStream,
  uploadImage,
  type StreamCallbacks,
} from '@/services/api'
import type { ConversationResponse, SendMessageResponse } from '@/types/api'

/**
 * Helpers privados do módulo
 */
function buildSendMessageResponse(): SendMessageResponse {
  return {
    userMessage: {
      id: 'user-id',
      role: 'user',
      content: 'Olá',
      imageUrl: null,
      createdAt: new Date().toISOString(),
    },
    assistantMessage: {
      id: 'assistant-id',
      role: 'assistant',
      content: 'Olá!',
      imageUrl: null,
      createdAt: new Date().toISOString(),
    },
  }
}

function buildCallbacks(): StreamCallbacks {
  return {
    onChunk: vi.fn(),
    onDone: vi.fn(),
    onError: vi.fn(),
  }
}

function buildSseResponse(networkChunks: string[]): Response {
  const encoder = new TextEncoder()

  const stream = new ReadableStream({
    start(controller) {
      for (const chunk of networkChunks) {
        controller.enqueue(encoder.encode(chunk))
      }
      controller.close()
    },
  })

  return new Response(stream, {
    status: 200,
    headers: {
      'Content-Type': 'text/event-stream',
    },
  })
}

function buildConversationResponse(
  overrides?: Partial<ConversationResponse>
): ConversationResponse {
  return {
    id: 'c1',
    title: 'Título original',
    createdAt: '2026-01-11T10:00:00Z',
    updatedAt: '2026-01-11T10:00:00Z',
    ...overrides,
  }
}

const supabaseAuthMocks = vi.hoisted(() => ({
  getSession: vi.fn(),
  signOut: vi.fn(),
}))

vi.mock('@/lib/supabase', () => ({
  supabase: {
    auth: {
      getSession: supabaseAuthMocks.getSession,
      signOut: supabaseAuthMocks.signOut,
    },
  },
}))

/**
 * Setup do fetch mock e reset do store de chat-store
 */
const fetchMock = vi.fn<typeof fetch>()

beforeEach(() => {
  vi.stubGlobal('fetch', fetchMock)
  supabaseAuthMocks.getSession.mockResolvedValue({
    data: {
      session: {
        access_token: 'fake-access-token',
      },
    },
    error: null,
  })
  supabaseAuthMocks.signOut.mockResolvedValue({ error: null })
})

afterEach(() => {
  vi.unstubAllGlobals()
  fetchMock.mockReset()
})

describe('sendMessageStream', () => {
  describe('Progressive Chunking', () => {
    it('should call onChunk for each received chunk', async () => {
      const callbacks = buildCallbacks()

      fetchMock.mockResolvedValue(
        buildSseResponse([
          'event: chunk\ndata: {"text": "Ol',
          'á"}\n\nevent: chunk\ndata: {"text":"!"}\n\n',
          `event: done\ndata: ${JSON.stringify(buildSendMessageResponse())}\n\n`,
        ])
      )

      await sendMessageStream('conversation-id', { content: 'Olá', attachmentId: null }, callbacks)

      expect(vi.mocked(callbacks.onChunk).mock.calls).toEqual([['Olá'], ['!']])
    })
  })

  describe('Event Done', () => {
    it('should call onDone with the final response', async () => {
      const response = buildSendMessageResponse()
      const callbacks = buildCallbacks()

      fetchMock.mockResolvedValue(
        buildSseResponse([`event: done\ndata: ${JSON.stringify(response)}\n\n`])
      )

      await sendMessageStream('conversation-id', { content: 'Olá', attachmentId: null }, callbacks)

      expect(callbacks.onDone).toHaveBeenCalledWith(response)
    })
  })

  describe('sendMessageStream line endings', () => {
    it('should process events delimited by LF', async () => {
      const callbacks = buildCallbacks()
      const response = buildSendMessageResponse()
      fetchMock.mockResolvedValueOnce(
        buildSseResponse([
          'event: chunk\ndata: {"text":"Olá"}\n\n',
          `event: done\ndata: ${JSON.stringify(response)}\n\n`,
        ])
      )

      await sendMessageStream(
        'conversation-id',
        { content: 'Teste', attachmentId: null },
        callbacks
      )

      expect(callbacks.onDone).toHaveBeenCalledWith(response)
    })

    it('should process events delimited by CRLF', async () => {
      const callbacks = buildCallbacks()
      const response = buildSendMessageResponse()
      fetchMock.mockResolvedValueOnce(
        buildSseResponse([
          'event: chunk\r\ndata: {"text":"Olá"}\r\n\r\n',
          `event: done\r\ndata: ${JSON.stringify(response)}\r\n\r\n`,
        ])
      )

      await sendMessageStream(
        'conversation-id',
        { content: 'Teste', attachmentId: null },
        callbacks
      )

      expect(callbacks.onChunk).toHaveBeenCalledWith('Olá')
    })

    it('should preserve a CRLF delimiter split across network chunks', async () => {
      const callbacks = buildCallbacks()
      const response = buildSendMessageResponse()
      fetchMock.mockResolvedValueOnce(
        buildSseResponse([
          'event: chunk\r\ndata: {"text":"A"}\r\n',
          '\r\nevent: done\r\n',
          `data: ${JSON.stringify(response)}\r\n\r\n`,
        ])
      )

      await sendMessageStream(
        'conversation-id',
        { content: 'Teste', attachmentId: null },
        callbacks
      )

      expect(callbacks.onDone).toHaveBeenCalledTimes(1)
    })

    it('should combine multiple data lines of the same event per the SSE protocol', async () => {
      const callbacks = buildCallbacks()
      fetchMock.mockResolvedValueOnce(
        buildSseResponse([
          'event: chunk\ndata: {"text":\ndata: "Olá"}\n\n',
          `event: done\ndata: ${JSON.stringify(buildSendMessageResponse())}\n\n`,
        ])
      )

      await sendMessageStream(
        'conversation-id',
        { content: 'Teste', attachmentId: null },
        callbacks
      )

      expect(callbacks.onChunk).toHaveBeenCalledWith('Olá')
    })
  })

  describe('Translation of error events', () => {
    it('should translate upstream_failure and forward the persisted userMessage to onError', async () => {
      const callbacks = buildCallbacks()

      const persistedUserMessage = {
        id: 'real-user-id',
        role: 'user' as const,
        content: 'Olá',
        imageUrl: null,
        createdAt: new Date().toISOString(),
      }

      fetchMock.mockResolvedValue(
        buildSseResponse([
          `event: error\ndata: ${JSON.stringify({
            error: { code: 'upstream_failure', message: 'Failure to communicate with Claude' },
            userMessage: persistedUserMessage,
          })}\n\n`,
        ])
      )

      await sendMessageStream('conversation-id', { content: 'Olá', attachmentId: null }, callbacks)

      expect(callbacks.onError).toHaveBeenCalledWith(
        'Falha ao comunicar com o Claude. Tenta novamente.',
        persistedUserMessage
      )
    })

    it('should translate empty_assistant_response and forward the persisted userMessage to onError', async () => {
      const callbacks = buildCallbacks()

      const persistedUserMessage = {
        id: 'real-user-id',
        role: 'user' as const,
        content: 'Olá',
        imageUrl: null,
        createdAt: new Date().toISOString(),
      }

      fetchMock.mockResolvedValue(
        buildSseResponse([
          `event: error\ndata: ${JSON.stringify({
            error: { code: 'empty_assistant_response', message: 'Claude returned no content' },
            userMessage: persistedUserMessage,
          })}\n\n`,
        ])
      )

      await sendMessageStream('conversation-id', { content: 'Olá', attachmentId: null }, callbacks)

      expect(callbacks.onError).toHaveBeenCalledWith(
        'O Claude não devolveu resposta. Tenta novamente.',
        persistedUserMessage
      )
    })

    it('should throw ApiError with translated message for a 404 before streaming starts', async () => {
      const callbacks = buildCallbacks()

      fetchMock.mockResolvedValue(
        new Response(JSON.stringify({ error: 'Conversation not found' }), {
          status: 404,
          headers: {
            'Content-Type': 'application/json',
          },
        })
      )

      await expect(
        sendMessageStream('conversation-id', { content: 'Olá', attachmentId: null }, callbacks)
      ).rejects.toThrowError('A conversa não foi encontrada.')

      // O pedido não foi aceite; a store precisa da rejeição para restaurar o input.
      expect(callbacks.onError).not.toHaveBeenCalled()
    })

    it('should identify a missing response body as an interruption after acceptance', async () => {
      fetchMock.mockResolvedValue(
        new Response(null, {
          status: 200,
        })
      )

      await expect(
        sendMessageStream(
          'conversation-id',
          { content: 'Olá', attachmentId: null },
          buildCallbacks()
        )
      ).rejects.toBeInstanceOf(StreamInterruptedError)
    })

    it('should use fallback message for unknown error code and still forward userMessage', async () => {
      const callbacks = buildCallbacks()
      const persistedUserMessage = {
        id: 'real-user-id',
        role: 'user' as const,
        content: 'Olá',
        imageUrl: null,
        createdAt: new Date().toISOString(),
      }

      fetchMock.mockResolvedValue(
        buildSseResponse([
          `event: error\ndata: ${JSON.stringify({
            error: { code: 'UNKNOWN', message: 'Unknown Error' },
            userMessage: persistedUserMessage,
          })}\n\n`,
        ])
      )

      await sendMessageStream('conversation-id', { content: 'Olá', attachmentId: null }, callbacks)

      expect(callbacks.onError).toHaveBeenCalledWith(
        'O streaming foi interrompido. Tenta novamente.',
        persistedUserMessage
      )
    })
  })

  it('should identify a stream without a terminal event as interrupted after acceptance', async () => {
    const callbacks = buildCallbacks()

    // Simula uma ligação cortada: envia um chunk e fecha, sem "done" nem "error"
    fetchMock.mockResolvedValue(buildSseResponse(['event: chunk\ndata: {"text": "Olá"}\n\n']))

    await expect(
      sendMessageStream('conversation-id', { content: 'Olá', attachmentId: null }, callbacks)
    ).rejects.toBeInstanceOf(StreamInterruptedError)

    expect(callbacks.onChunk).toHaveBeenCalledWith('Olá')
    expect(callbacks.onDone).not.toHaveBeenCalled()
  })

  it('should identify malformed SSE data as an interruption after acceptance', async () => {
    fetchMock.mockResolvedValue(buildSseResponse(['event: chunk\ndata: {invalid-json}\n\n']))

    await expect(
      sendMessageStream('conversation-id', { content: 'Olá', attachmentId: null }, buildCallbacks())
    ).rejects.toBeInstanceOf(StreamInterruptedError)
  })
})

describe('renameConversation', () => {
  it('should return the updated conversation on success', async () => {
    const updated = buildConversationResponse({ title: 'Novo Título' })

    fetchMock.mockResolvedValue(new Response(JSON.stringify(updated), { status: 200 }))

    const result = await renameConversation('c1', { title: 'Novo Título' })

    expect(result).toEqual(updated)
  })

  it('should send a PATCH request with the given title as-is', async () => {
    fetchMock.mockResolvedValue(
      new Response(JSON.stringify(buildConversationResponse()), { status: 200 })
    )

    await renameConversation('c1', { title: 'Novo Título' })

    // Verifica o corpo real enviado, não só que fetch foi chamado
    // renameConversation não faz trim -> essa é responsabilidade de quem chama
    // (Sidebar já envia editingValue.trim()), o serviço só transporta o body.
    const [, requestInit] = fetchMock.mock.calls.at(-1)!
    expect(JSON.parse(requestInit!.body as string)).toEqual({ title: 'Novo Título' })
  })
})

describe('renameConversation -> errors', () => {
  it('should throw ApiError with translated message for 404', async () => {
    fetchMock.mockResolvedValue(new Response(null, { status: 404 }))

    await expect(renameConversation('id_inexistente', { title: 'X' })).rejects.toThrowError(
      'A conversa não foi encontrada.'
    )
  })

  it('should throw ApiError on 400 validation failure', async () => {
    fetchMock.mockResolvedValue(new Response(null, { status: 400 }))

    await expect(renameConversation('c1', { title: '' })).rejects.toBeInstanceOf(ApiError)
  })
})

describe('deleteConversation', () => {
  it('should resolve without error on 204 No Content', async () => {
    fetchMock.mockResolvedValue(new Response(null, { status: 204 }))

    await expect(deleteConversation('c1')).resolves.toBeUndefined()
  })

  it('should throw ApiError on 404', async () => {
    fetchMock.mockResolvedValue(new Response(null, { status: 404 }))

    await expect(deleteConversation('id_inexistente')).rejects.toThrowError(
      'A conversa não foi encontrada.'
    )
  })
})

describe('getMessages', () => {
  it('should request the first page without cursor query params', async () => {
    fetchMock.mockResolvedValue(
      new Response(JSON.stringify({ items: [], nextBefore: null }), { status: 200 })
    )

    await getMessages('conversation-id')

    const [url] = fetchMock.mock.calls[0]
    expect(String(url)).not.toContain('beforeCreatedAt')
    expect(String(url)).not.toContain('beforeId')
  })

  it('should send both cursor query params for a composite cursor', async () => {
    fetchMock.mockResolvedValue(
      new Response(JSON.stringify({ items: [], nextBefore: null }), { status: 200 })
    )

    await getMessages('conversation-id', {
      createdAt: '2026-07-21T10:30:00.000Z',
      id: '11111111-1111-1111-1111-111111111111',
    })

    expect(fetch).toHaveBeenCalledWith(
      expect.stringContaining(
        'beforeCreatedAt=2026-07-21T10%3A30%3A00.000Z&beforeId=11111111-1111-1111-1111-111111111111'
      ),
      expect.anything()
    )
  })

  it('should distinguish two messages with the same createdAt via the id cursor', async () => {
    fetchMock.mockResolvedValue(
      new Response(JSON.stringify({ items: [], nextBefore: null }), { status: 200 })
    )

    await getMessages('conversation-id', {
      createdAt: '2026-07-21T10:30:00.000Z',
      id: '22222222-2222-2222-2222-222222222222',
    })

    expect(fetch).toHaveBeenCalledWith(
      expect.stringContaining('beforeId=22222222-2222-2222-2222-222222222222'),
      expect.anything()
    )
  })
})

describe('private attachments', () => {
  it('should return attachmentId and an authenticated URL on upload', async () => {
    const response = {
      attachmentId: 'attachment-id',
      imageUrl: '/api/conversations/conversation-id/attachments/attachment-id',
    }
    fetchMock.mockResolvedValueOnce(
      new Response(JSON.stringify(response), {
        status: 200,
        headers: { 'Content-Type': 'application/json' },
      })
    )

    const result = await uploadImage(
      'conversation-id',
      new File(['image'], 'image.png', { type: 'image/png' })
    )

    expect(result).toEqual(response)
  })

  it('should send the file under the file key in the FormData', async () => {
    fetchMock.mockResolvedValueOnce(
      new Response(JSON.stringify({ attachmentId: 'attachment-id', imageUrl: '/x' }), {
        status: 200,
      })
    )

    await uploadImage('conversation-id', new File(['image'], 'image.png', { type: 'image/png' }))

    const [, requestInit] = fetchMock.mock.calls.at(-1)!
    const body = requestInit!.body as FormData
    expect(body.get('file')).toBeInstanceOf(File)
  })

  it('should throw ApiError on 400 for invalid content type', async () => {
    fetchMock.mockResolvedValue(new Response(null, { status: 400 }))

    await expect(
      uploadImage('c1', new File(['conteudo-fake'], 'foto.png', { type: 'image/png' }))
    ).rejects.toBeInstanceOf(ApiError)
  })

  it('should send attachmentId and never send imageUrl to the messages endpoint', async () => {
    const callbacks = buildCallbacks()
    fetchMock.mockResolvedValueOnce(
      buildSseResponse([`event: done\ndata: ${JSON.stringify(buildSendMessageResponse())}\n\n`])
    )

    await sendMessageStream(
      'conversation-id',
      { content: '', attachmentId: 'attachment-id' },
      callbacks
    )

    const request = fetchMock.mock.calls[0]?.[1]
    expect(JSON.parse(String(request?.body))).toEqual({
      content: '',
      attachmentId: 'attachment-id',
    })
  })
})

describe('fetchPrivateImage', () => {
  it('should add the current bearer token to the request', async () => {
    fetchMock.mockResolvedValue(new Response(new Blob(['image']), { status: 200 }))

    await fetchPrivateImage('/api/conversations/c1/attachments/a1')

    const headers = new Headers(fetchMock.mock.calls[0][1]?.headers)
    expect(headers.get('Authorization')).toBe('Bearer fake-access-token')
  })

  it('should resolve with the response body as a Blob', async () => {
    fetchMock.mockResolvedValue(new Response(new Blob(['image']), { status: 200 }))

    const result = await fetchPrivateImage('/api/conversations/c1/attachments/a1')

    expect(result).toBeInstanceOf(Blob)
  })

  it('should forward the AbortSignal to fetch', async () => {
    fetchMock.mockResolvedValue(new Response(new Blob(['image']), { status: 200 }))
    const controller = new AbortController()

    await fetchPrivateImage('/api/conversations/c1/attachments/a1', controller.signal)

    const [, requestInit] = fetchMock.mock.calls.at(-1)!
    expect(requestInit?.signal).toBe(controller.signal)
  })

  it('should throw ApiError on an invalid HTTP response', async () => {
    fetchMock.mockResolvedValue(new Response(null, { status: 404 }))

    await expect(fetchPrivateImage('/api/conversations/c1/attachments/a1')).rejects.toBeInstanceOf(
      ApiError
    )
  })
})

describe('authenticated requests', () => {
  it('should adds the current bearer token to JSON requests', async () => {
    fetchMock.mockResolvedValue(
      new Response(JSON.stringify([]), {
        status: 200,
        headers: { 'Content-Type': 'application/json' },
      })
    )

    await getConversations()

    const headers = new Headers(fetchMock.mock.calls[0][1]?.headers)
    expect(headers.get('Authorization')).toBe('Bearer fake-access-token')
  })

  it('should does not override the multipart content type', async () => {
    fetchMock.mockResolvedValue(
      new Response(JSON.stringify({ attachmentId: 'attachment-id', imageUrl: '/x' }), {
        status: 200,
      })
    )
    const file = new File(['image'], 'image.png', { type: 'image/png' })

    await uploadImage('conversation-id', file)

    const headers = new Headers(fetchMock.mock.calls[0][1]?.headers)
    expect(headers.has('Content-Type')).toBe(false)
  })

  it('should clears the local Supabase session after a 401 response', async () => {
    fetchMock.mockResolvedValue(new Response(null, { status: 401 }))

    await getConversations().catch(() => undefined)

    expect(supabaseAuthMocks.signOut).toHaveBeenCalledWith({ scope: 'local' })
  })

  it('should fails before fetch when no access token exists', async () => {
    supabaseAuthMocks.getSession.mockResolvedValue({
      data: { session: null },
      error: null,
    })

    await getConversations().catch(() => undefined)

    expect(fetchMock).not.toHaveBeenCalled()
  })
})
