/**
 * Testes da camada de acesso HTTP/SSE.
 * Verificam o comportamento público de sendMessageStream:
 * parsing incremental, eventos terminais e tradução de erros.
 * A única fronteira mockada é global.fetch.
 */

import {
  sendMessageStream,
  type StreamCallbacks,
} from '@/services/api';
import type { SendMessageResponse } from '@/types/api';

/**
 * Helpers privados do módulo
 */
function buildSendMessageResponse() : SendMessageResponse {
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
  };
}

function buildCallbacks() : StreamCallbacks {
  return {
    onChunk: vi.fn(),
    onDone: vi.fn(),
    onError: vi.fn(),
  };
}

function buildSseResponse(networkChunks: string[]) : Response {
  const encoder = new TextEncoder();

  const stream = new ReadableStream({
    start(controller) {
      for (const chunk of networkChunks) {
        controller.enqueue(encoder.encode(chunk));
      }
      controller.close();
    },
  });

  return new Response(stream, {
    status: 200,
    headers: {
      'Content-Type': 'text/event-stream',
    },
  });
}

/**
 * Setup do fetch mock e reset do store de chat-store
 */
const fetchMock = vi.fn<typeof fetch>();

beforeEach(() => {
  vi.stubGlobal('fetch', fetchMock);
});

afterEach(() => {
  vi.unstubAllGlobals();
});

describe('sendMessageStream', () => {
  describe('Progressive Chunking', () => {
    it('should call onChunk for each received chunk', async () => {

      const callbacks = buildCallbacks();

      fetchMock.mockResolvedValue(buildSseResponse([
        'event: chunk\ndata: {"text": "Ol',
        'á"}\n\nevent: chunk\ndata: {"text":"!"}\n\n',
        `event: done\ndata: ${JSON.stringify(buildSendMessageResponse())}\n\n`,
      ]));

      await sendMessageStream(
        'conversation-id',
        { content: 'Olá' },
        callbacks,
      );

      expect(vi.mocked(callbacks.onChunk).mock.calls).toEqual([
        ['Olá'],
        ['!'],
      ]);
    });
  });

  describe('Event Done', () => {
    it('should call onDone with the final response', async () => {
      const response = buildSendMessageResponse();
      const callbacks = buildCallbacks();

      fetchMock.mockResolvedValue(buildSseResponse([
        `event: done\ndata: ${JSON.stringify(response)}\n\n`,
      ]));

      await sendMessageStream(
        'conversation-id',
        { content: 'Olá' },
        callbacks,
      );

      expect(callbacks.onDone).toHaveBeenCalledWith(response);
    });
  });

  describe('Translation of error events', () => {
    it('should translate STREAM_FAILED before calling onError', async () => {
      const callbacks = buildCallbacks();

      fetchMock.mockResolvedValue(buildSseResponse([
        `event: error\ndata: {"error": {"code": "STREAM_FAILED", "message": "Failure to communicate with Claude"}}\n\n`,
      ]));

      await sendMessageStream(
        'conversation-id',
        { content: 'Olá' },
        callbacks,
      );

      expect(callbacks.onError).toHaveBeenCalledWith(
        'Falha ao comunicar com o Claude. Tenta novamente.'
      );
    });

    it('should translate 404 before calling onError', async () => {
      const callbacks = buildCallbacks();

      fetchMock.mockResolvedValue(
        new Response(
          JSON.stringify({ error: 'Conversation not found' }),
          {
            status: 404,
            headers: {
              'Content-Type': 'application/json',
            },
          },
        ),
      );

      await sendMessageStream(
        'conversation-id',
        { content: 'Olá' },
        callbacks,
      );

      expect(callbacks.onError).toHaveBeenCalledWith('A conversa não foi encontrada.');
    });

    it('should throw when the response body is missing', async () => {
      fetchMock.mockResolvedValue(
        new Response(null, {
          status: 200,
        }),
      );

      await expect(sendMessageStream(
        'conversation-id',
        { content: 'Olá' },
        buildCallbacks(),
      )).rejects.toThrow('O servidor não devolveu um stream válido.');
    });

    it('should use fallback message for unknown error code', async () => {
      const callbacks = buildCallbacks();

      fetchMock.mockResolvedValue(buildSseResponse([
        `event: error\ndata: {"error": {"code": "UNKNOWN", "message": "Unknown Error"}}\n\n`,
      ]));

      await sendMessageStream(
        'conversation-id',
        { content: 'Olá' },
        callbacks,
      );

      expect(callbacks.onError).toHaveBeenCalledWith('O streaming foi interrompido. Tenta novamente.');
    });
  });
});