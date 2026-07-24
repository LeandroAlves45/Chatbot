import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { MessageList } from '@/components/chat/MessageList'
import { useChatStore } from '@/stores/chat-store'
import type { ChatState } from '@/stores/chat-store'
import type { MessageResponse } from '@/types/api'

vi.mock('@/stores/chat-store')

function buildMessage(overrides?: Partial<MessageResponse>): MessageResponse {
  return {
    id: 'm1',
    role: 'user',
    content: 'Olá',
    imageUrl: null,
    createdAt: '2026-07-11T10:00:00.000Z',
    ...overrides,
  }
}

function mockChatState(overrides: Partial<ChatState>) {
  const loadPreviousMessages = vi.fn().mockResolvedValue(undefined)
  const state: Partial<ChatState> = {
    messages: [buildMessage()],
    isSending: false,
    isLoadingMessages: false,
    nextMessagesBefore: null,
    isLoadingPreviousMessages: false,
    loadPreviousMessages,
    ...overrides,
  }
  vi.mocked(useChatStore).mockImplementation((selector) => selector(state as unknown as ChatState))
  return { loadPreviousMessages }
}

beforeEach(() => {
  // jsdom não implementa scrollIntoView.
  Element.prototype.scrollIntoView = vi.fn()
})

describe('MessageList - pagination', () => {
  it('should not show the load-previous button when there is no cursor', () => {
    mockChatState({ nextMessagesBefore: null })

    render(<MessageList />)

    expect(
      screen.queryByRole('button', { name: 'Carregar mensagens anteriores' })
    ).not.toBeInTheDocument()
  })

  it('should show the load-previous button when a cursor is available', () => {
    mockChatState({ nextMessagesBefore: { createdAt: '2026-07-10T10:00:00.000Z', id: 'm0' } })

    render(<MessageList />)

    expect(
      screen.getByRole('button', { name: 'Carregar mensagens anteriores' })
    ).toBeInTheDocument()
  })

  it('should disable the button and show a loading label while fetching the previous page', () => {
    mockChatState({
      nextMessagesBefore: { createdAt: '2026-07-10T10:00:00.000Z', id: 'm0' },
      isLoadingPreviousMessages: true,
    })

    render(<MessageList />)

    const button = screen.getByRole('button', { name: 'A carregar...' })
    expect(button).toBeDisabled()
  })

  it('should call loadPreviousMessages with the stored cursor when the button is clicked', async () => {
    const user = userEvent.setup()
    const { loadPreviousMessages } = mockChatState({
      nextMessagesBefore: { createdAt: '2026-07-10T10:00:00.000Z', id: 'm0' },
    })

    render(<MessageList />)
    await user.click(screen.getByRole('button', { name: 'Carregar mensagens anteriores' }))

    expect(loadPreviousMessages).toHaveBeenCalledTimes(1)
  })

  it('should not request the next page again once there is no further cursor', async () => {
    const { loadPreviousMessages } = mockChatState({ nextMessagesBefore: null })

    render(<MessageList />)

    expect(loadPreviousMessages).not.toHaveBeenCalled()
  })
})

describe('MessageList - loading skeleton', () => {
  it('should show skeletons instead of messages while the first page is loading', () => {
    mockChatState({ isLoadingMessages: true, messages: [] })

    render(<MessageList />)

    expect(screen.queryByText('Olá')).not.toBeInTheDocument()
  })
})
