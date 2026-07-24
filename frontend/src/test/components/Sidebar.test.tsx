/**
 * Testes para a Sidebar
 */
import { render, screen, within } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { Sidebar } from '@/components/layout/Sidebar'
import { useChatStore } from '@/stores/chat-store'
import { toast } from 'sonner'
import { ApiError } from '@/services/api'
import type { ConversationResponse } from '@/types/api'

vi.mock('sonner', () => ({
  toast: {
    error: vi.fn(),
    success: vi.fn(),
  },
}))

function buildConversation(overrides?: Partial<ConversationResponse>): ConversationResponse {
  return {
    id: 'c1',
    title: 'Conversa de teste',
    createdAt: '2026-07-11T10:00:00Z',
    updatedAt: '2026-07-11T10:00:00Z',
    ...overrides,
  }
}

function getDesktopSidebar() {
  return within(screen.getByRole('complementary', { name: 'Conversas' }))
}

const initialChatState = useChatStore.getState()

beforeEach(() => {
  useChatStore.setState(initialChatState, true)
  vi.clearAllMocks()

  HTMLDialogElement.prototype.showModal = vi.fn(function (this: HTMLDialogElement) {
    this.open = true
  })
  HTMLDialogElement.prototype.close = vi.fn(function (this: HTMLDialogElement) {
    this.open = false
  })
})

describe('Sidebar -> rename feedback', () => {
  it('should call toast.error with a readable message when rename fails', async () => {
    const user = userEvent.setup()
    useChatStore.setState({
      conversations: [buildConversation()],
      renameConversation: vi.fn().mockRejectedValue(new ApiError(400, 'Título inválido')),
    })

    render(<Sidebar />)
    const desktop = getDesktopSidebar()

    // Abre o modo edição inline e confirma com Enter
    await user.click(desktop.getByLabelText('Renomear conversa'))
    const input = desktop.getByDisplayValue('Conversa de teste')
    await user.clear(input)
    await user.type(input, 'Novo título{Enter}')

    expect(toast.error).toHaveBeenCalledWith('Título inválido')
  })

  it('should not call any toast when rename is successful', async () => {
    const user = userEvent.setup()
    useChatStore.setState({
      conversations: [buildConversation()],
      renameConversation: vi.fn().mockResolvedValue(undefined),
    })

    render(<Sidebar />)
    const desktop = getDesktopSidebar()

    await user.click(desktop.getByLabelText('Renomear conversa'))
    const input = desktop.getByDisplayValue('Conversa de teste')
    await user.clear(input)
    await user.type(input, 'Novo título{Enter}')

    expect(toast.error).not.toHaveBeenCalled()
  })
})

describe('Sidebar -> delete feedback', () => {
  it('should call toast.success with the deleted conversation title', async () => {
    const user = userEvent.setup()
    useChatStore.setState({
      conversations: [buildConversation({ title: 'Conversa a apagar' })],
      deleteConversation: vi.fn().mockResolvedValue(undefined),
    })

    render(<Sidebar />)
    const desktop = getDesktopSidebar()

    await user.click(desktop.getByLabelText('Apagar conversa'))
    await user.click(await screen.findByRole('button', { name: 'Apagar' }))

    expect(toast.success).toHaveBeenCalledWith('Conversa "Conversa a apagar" apagada com sucesso.')
  })

  it('should call toast.error when delete fails', async () => {
    const user = userEvent.setup()
    useChatStore.setState({
      conversations: [buildConversation()],
      deleteConversation: vi.fn().mockRejectedValue(new ApiError(500, 'Erro de teste')),
    })

    render(<Sidebar />)
    const desktop = getDesktopSidebar()

    await user.click(desktop.getByLabelText('Apagar conversa'))
    await user.click(await screen.findByRole('button', { name: 'Apagar' }))

    expect(toast.error).toHaveBeenCalledWith('Erro de teste')
  })
})

describe('Sidebar -> mobile dialog', () => {
  it('should call showModal when opened on mobile', () => {
    const { rerender } = render(<Sidebar isOpen={false} />)

    rerender(<Sidebar isOpen={true} />)

    expect(HTMLDialogElement.prototype.showModal).toHaveBeenCalled()
  })

  it('should call onClose exactly once when Escape triggers the cancel event', () => {
    const onClose = vi.fn()
    render(<Sidebar isOpen={true} onClose={onClose} />)

    const dialog = document.querySelector('dialog')!
    dialog.dispatchEvent(new Event('cancel', { cancelable: true }))

    expect(onClose).toHaveBeenCalledTimes(1)
  })

  it('should remain accessible in desktop without depending on mobile state', () => {
    render(<Sidebar isOpen={false} />)

    expect(screen.getByRole('complementary', { name: 'Conversas' })).toBeInTheDocument()
  })
})

describe('Sidebar -> open button', () => {
  it('should render the dialog content marked with aria-label Conversas', () => {
    render(<Sidebar isOpen={true} />)

    const dialogs = screen.getAllByLabelText('Conversas')
    expect(dialogs.length).toBeGreaterThanOrEqual(2)
  })
})
