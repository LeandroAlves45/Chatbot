/**
 * Testes da camada de acesso HTTP/SSE.
 * Verificam o comportamento público de sendMessageStream:
 * parsing incremental, eventos terminais e tradução de erros.
 * A única fronteira mockada é global.fetch.
 */

import { sendMessageStream, type StreamCallbacks } from '@/services/api'
import { renameConversation, deleteConversation, uploadImage, ApiError } from '@/services/api'
import type { ConversationResponse, UploadImageResponse, SendMessageResponse } from '@/types/api'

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

/**
 * Setup do fetch mock e reset do store de chat-store
 */
const fetchMock = vi.fn<typeof fetch>()

beforeEach(() => {
  vi.stubGlobal('fetch', fetchMock)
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

      await sendMessageStream('conversation-id', { content: 'Olá' }, callbacks)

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

      await sendMessageStream('conversation-id', { content: 'Olá' }, callbacks)

      expect(callbacks.onDone).toHaveBeenCalledWith(response)
    })
  })

  describe('Translation of error events', () => {
    it('should translate STREAM_FAILED before calling onError', async () => {
      const callbacks = buildCallbacks()

      fetchMock.mockResolvedValue(
        buildSseResponse([
          `event: error\ndata: {"error": {"code": "STREAM_FAILED", "message": "Failure to communicate with Claude"}}\n\n`,
        ])
      )

      await sendMessageStream('conversation-id', { content: 'Olá' }, callbacks)

      expect(callbacks.onError).toHaveBeenCalledWith(
        'Falha ao comunicar com o Claude. Tenta novamente.'
      )
    })

    it('should translate 404 before calling onError', async () => {
      const callbacks = buildCallbacks()

      fetchMock.mockResolvedValue(
        new Response(JSON.stringify({ error: 'Conversation not found' }), {
          status: 404,
          headers: {
            'Content-Type': 'application/json',
          },
        })
      )

      await sendMessageStream('conversation-id', { content: 'Olá' }, callbacks)

      expect(callbacks.onError).toHaveBeenCalledWith('A conversa não foi encontrada.')
    })

    it('should throw when the response body is missing', async () => {
      fetchMock.mockResolvedValue(
        new Response(null, {
          status: 200,
        })
      )

      await expect(
        sendMessageStream('conversation-id', { content: 'Olá' }, buildCallbacks())
      ).rejects.toThrow('O servidor não devolveu um stream válido.')
    })

    it('should use fallback message for unknown error code', async () => {
      const callbacks = buildCallbacks()

      fetchMock.mockResolvedValue(
        buildSseResponse([
          `event: error\ndata: {"error": {"code": "UNKNOWN", "message": "Unknown Error"}}\n\n`,
        ])
      )

      await sendMessageStream('conversation-id', { content: 'Olá' }, callbacks)

      expect(callbacks.onError).toHaveBeenCalledWith(
        'O streaming foi interrompido. Tenta novamente.'
      )
    })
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

describe('uploadImage', () => {
  function buildImageFile(): File {
    return new File(['conteudo-fake'], 'foto.png', { type: 'image/png' })
  }

  it('should return the imageUrl on success', async () => {
    const response: UploadImageResponse = { imageUrl: '/uploads/c1/foto.png' }

    fetchMock.mockResolvedValue(new Response(JSON.stringify(response), { status: 200 }))

    const result = await uploadImage('c1', buildImageFile())

    expect(result).toEqual(response)
  })

  it('should send a FormData body with an image file', async () => {
    fetchMock.mockResolvedValue(new Response(JSON.stringify({ imageUrl: '/x' }), { status: 200 }))

    await uploadImage('c1', buildImageFile())

    const [, requestInit] = fetchMock.mock.calls.at(-1)!
    const body = requestInit!.body as FormData
    expect(body.get('image')).toBeInstanceOf(File)
  })

  it('should throw ApiError on 400 for invalid content type', async () => {
    fetchMock.mockResolvedValue(new Response(null, { status: 400 }))

    await expect(uploadImage('c1', buildImageFile())).rejects.toBeInstanceOf(ApiError)
  })
})
