/**
 * Testes para a Sidebar
 */
import { render, screen } from '@testing-library/react'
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

const initialChatState = useChatStore.getState()

beforeEach(() => {
  useChatStore.setState(initialChatState, true)
  vi.clearAllMocks()
})

describe('Sidebar -> rename feedback', () => {
  it('should call toast.error with a readable message when rename fails', async () => {
    const user = userEvent.setup()
    useChatStore.setState({
      conversations: [buildConversation()],
      renameConversation: vi.fn().mockRejectedValue(new ApiError(400, 'Título inválido')),
    })

    render(<Sidebar />)

    // Abre o modo edição inline e confirma com Enter
    await user.click(screen.getByLabelText('Renomear conversa'))
    const input = screen.getByDisplayValue('Conversa de teste')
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

    await user.click(screen.getByLabelText('Renomear conversa'))
    const input = screen.getByDisplayValue('Conversa de teste')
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

    await user.click(screen.getByLabelText('Apagar conversa'))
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

    await user.click(screen.getByLabelText('Apagar conversa'))
    await user.click(await screen.findByRole('button', { name: 'Apagar' }))

    expect(toast.error).toHaveBeenCalledWith('Erro de teste')
  })
})
