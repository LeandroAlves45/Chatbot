import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { EmptyState } from '@/components/chat/EmptyState'
import { useChatStore } from '@/stores/chat-store'

vi.mock('@/stores/chat-store')

describe('EmptyState', () => {
  it('should create a conversation with a default title when only an image is sent', async () => {
    const createConversation = vi.fn().mockResolvedValue(undefined)
    const sendMessage = vi.fn().mockResolvedValue(undefined)
    const setPendingImage = vi.fn()
    const state = {
      pendingImage: new File(['image'], 'photo.png', { type: 'image/png' }),
      isUploadingImage: false,
      isSending: false,
      createConversation,
      sendMessage,
      setPendingImage,
    }
    vi.mocked(useChatStore).mockImplementation((selector) =>
      selector(state as unknown as ReturnType<typeof useChatStore.getState>)
    )
    render(<EmptyState />)

    await userEvent.click(screen.getByRole('button', { name: 'Enviar mensagem' }))

    expect(createConversation).toHaveBeenCalledWith('Nova conversa com imagem')
  })

  it('should create a conversation with the trimmed message as its title', async () => {
    const createConversation = vi.fn().mockResolvedValue(undefined)
    const sendMessage = vi.fn().mockResolvedValue(undefined)
    const state = {
      pendingImage: null,
      isUploadingImage: false,
      isSending: false,
      createConversation,
      sendMessage,
      setPendingImage: vi.fn(),
    }
    vi.mocked(useChatStore).mockImplementation((selector) =>
      selector(state as unknown as ReturnType<typeof useChatStore.getState>)
    )
    render(<EmptyState />)

    await userEvent.type(screen.getByRole('textbox'), '  Olá Claude  ')
    await userEvent.click(screen.getByRole('button', { name: 'Enviar mensagem' }))

    expect(createConversation).toHaveBeenCalledWith('Olá Claude')
  })
})
