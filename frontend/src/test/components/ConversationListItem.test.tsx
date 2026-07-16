/**
 * Testes para o componente ConversationListItem.
 */

import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { ConversationListItem } from '@/components/conversation/ConversationListItem'
import type { ConversationResponse } from '@/types/api'

/**
 * Helpers
 */
function buildConversation(overrides?: Partial<ConversationResponse>): ConversationResponse {
  return {
    id: 'c1',
    title: 'Conversa de teste',
    createdAt: '2026-07-11T10:00:00Z',
    updatedAt: '2026-07-11T10:00:00Z',
    ...overrides,
  }
}

interface RenderOptions {
  isActive?: boolean
}

function renderItem(options?: RenderOptions) {
  const onSelect = vi.fn()
  const onRename = vi.fn()
  const onRequestDelete = vi.fn()
  const conversation = buildConversation()

  render(
    <ConversationListItem
      conversation={conversation}
      isActive={options?.isActive ?? false}
      onSelect={onSelect}
      onRename={onRename}
      onRequestDelete={onRequestDelete}
    />
  )

  return { onSelect, onRename, onRequestDelete, conversation }
}

describe('ConversationListItem', () => {
  it('should call onSelect with the conversation id when clicked', async () => {
    const user = userEvent.setup()
    const { conversation, onSelect } = renderItem()

    await user.click(screen.getByText(conversation.title))

    expect(onSelect).toHaveBeenCalledWith(conversation.id)
  })

  it('should call onRename with id and current title on pencil click', async () => {
    const user = userEvent.setup()
    const { conversation, onRename } = renderItem()

    await user.click(screen.getByLabelText('Renomear conversa'))

    expect(onRename).toHaveBeenCalledWith(conversation.id, conversation.title)
  })

  it('should call onRequestDelete with the conversation id on trash click', async () => {
    const user = userEvent.setup()
    const { conversation, onRequestDelete } = renderItem()

    await user.click(screen.getByLabelText('Apagar conversa'))

    expect(onRequestDelete).toHaveBeenCalledWith(conversation.id)
  })

  it('should not call onSelect when the rename button is clicked', async () => {
    const user = userEvent.setup()
    const { onSelect } = renderItem()

    await user.click(screen.getByLabelText('Renomear conversa'))

    // Confirma o stopPropagation() dos handlers dos botões de ação
    expect(onSelect).not.toHaveBeenCalled()
  })

  it('should not call onSelect when the delete button is clicked', async () => {
    const user = userEvent.setup()
    const { onSelect } = renderItem()

    await user.click(screen.getByLabelText('Apagar conversa'))

    expect(onSelect).not.toHaveBeenCalled()
  })
})
