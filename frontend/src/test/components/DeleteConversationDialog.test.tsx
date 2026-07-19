/**
 * Testes para o componente DeleteConversationDialog.
 */

import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { DeleteConversationDialog } from '@/components/conversation/DeleteConversationDialog'

function renderDialog(isOpen: boolean) {
  const onConfirm = vi.fn()
  const onCancel = vi.fn()

  render(
    <DeleteConversationDialog
      isOpen={isOpen}
      conversationTitle="Conversa de a apagar"
      onConfirm={onConfirm}
      onCancel={onCancel}
    />
  )

  return { onConfirm, onCancel }
}

describe('DeleteConversationDialog', () => {
  it('should not render the popup when isOpen is false', () => {
    renderDialog(false)

    expect(screen.queryByText('Apagar conversa')).not.toBeInTheDocument()
  })

  it('should render the confirmation text with the conversation title when isOpen is true', () => {
    renderDialog(true)

    expect(screen.getByText(/Conversa de a apagar/)).toBeInTheDocument()
  })

  it('should call onConfirm when the confirm button is clicked', async () => {
    const user = userEvent.setup()
    const { onConfirm } = renderDialog(true)

    await user.click(screen.getByRole('button', { name: 'Apagar' }))

    expect(onConfirm).toHaveBeenCalled()
  })

  it('should call onCancel when the cancel button is clicked', async () => {
    const user = userEvent.setup()
    const { onCancel } = renderDialog(true)

    await user.click(screen.getByRole('button', { name: 'Cancelar' }))

    expect(onCancel).toHaveBeenCalled()
  })

  it('should call onCancel when dismissed via Escape key (not the Cancel button)', async () => {
    const user = userEvent.setup()
    const { onCancel } = renderDialog(true)

    await user.keyboard('{Escape}')

    expect(onCancel).toHaveBeenCalledTimes(1)
  })
})
