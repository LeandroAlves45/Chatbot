/**
 * Testes do MessageBubble — componente de apresentação.
 * Verifica layout por role (user vs assistant), conteúdo visível e timestamp.
 * formatAssistantContent é exercitado via render real (sem mock).
 */

import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { useState } from 'react'
import { MessageBubble } from '@/components/chat/MessageBubble'
import type { MessageResponse } from '@/types/api'
import { formatMessageTime } from '@/lib/format-date'

vi.mock('@/components/chat/PrivateImage', () => ({
  PrivateImage: ({ imageUrl }: { imageUrl: string }) => (
    <div data-testid="private-image">{imageUrl}</div>
  ),
}))

/**
 * Constantes da fixture
 */
const FIXTURE_DATE = '2026-07-11T14:30:00'
const FIXTURE_ID = 'msg-001'
const FIXTURE_IMAGE_URL = null

/**
 * Constrói MessageResponse com defaults sensatos; overrides via Partial.
 */
function buildMessage(overrides?: Partial<MessageResponse>): MessageResponse {
  return {
    id: FIXTURE_ID,
    role: 'user',
    content: 'Olá, Claude!',
    imageUrl: FIXTURE_IMAGE_URL,
    createdAt: FIXTURE_DATE,
    ...overrides,
  }
}

/**
 * Renderiza MessageBubble e devolve a message passada (para asserts).
 */
function renderMessageBubble(messageOverrides?: Partial<MessageResponse>) {
  const message = buildMessage(messageOverrides)
  render(<MessageBubble message={message} />)
  return { message }
}

describe('MessageBubble - role user', () => {
  it('should render user content in the bubble', () => {
    renderMessageBubble({ role: 'user', content: 'Texto do utilizador' })

    expect(screen.getByText('Texto do utilizador')).toBeInTheDocument()
  })

  it('should not render assistant avatar for user messages', () => {
    renderMessageBubble({ role: 'user' })

    expect(screen.queryByRole('img', { name: 'Claude' })).toBeNull()
  })

  it('should render formatted timestamp below user bubble', () => {
    renderMessageBubble({ role: 'user', createdAt: FIXTURE_DATE })

    expect(screen.getByText(formatMessageTime(FIXTURE_DATE))).toBeInTheDocument()
  })
})

describe('MessageBubble - role assistant', () => {
  it('should render assistant avatar with accessible name Claude', () => {
    renderMessageBubble({ role: 'assistant' })

    expect(screen.getByRole('img', { name: 'Claude' })).toBeInTheDocument()
  })

  it('should render assistant content as plain text', () => {
    renderMessageBubble({
      role: 'assistant',
      content: 'Resposta do Claude',
    })

    expect(screen.getByText('Resposta do Claude')).toBeInTheDocument()
  })

  it('should strip markdown heading markers from assistant content', () => {
    renderMessageBubble({
      role: 'assistant',
      content: '# Título\n\nParágrafo normal',
    })

    expect(screen.getByText(/Título/)).toBeInTheDocument()
    expect(screen.queryByText('# Título')).toBeNull()
    expect(screen.getByText(/Parágrafo normal/)).toBeInTheDocument()
  })

  it('should preserve newlines in assistant content (whitespace-pre-wrap)', () => {
    renderMessageBubble({
      role: 'assistant',
      content: 'Linha 1\nLinha 2',
    })

    const paragraph = screen.getByText(/Linha 1/)
    expect(paragraph).toHaveClass('whitespace-pre-wrap')
    expect(paragraph.textContent).toContain('Linha 2')
  })

  it('should render formatted timestamp below assistant bubble', () => {
    renderMessageBubble({ role: 'assistant', createdAt: FIXTURE_DATE })

    expect(screen.getByText(formatMessageTime(FIXTURE_DATE))).toBeInTheDocument()
  })
})

describe('MessageBubble - layout / visual contract', () => {
  it('should align user bubble to the right', () => {
    renderMessageBubble({ role: 'user', content: 'Alinhado à direita' })

    const wrapper = screen.getByText('Alinhado à direita').closest('.items-end')
    expect(wrapper).not.toBeNull()
  })

  it('should assistant block is left aligned with avatar + text column', () => {
    renderMessageBubble({ role: 'assistant' })

    const avatar = screen.getByRole('img', { name: 'Claude' })
    expect(avatar.parentElement).toHaveClass('flex')
  })
})

describe('MessageBubble - image attachment', () => {
  it('should render PrivateImage when the message has an imageUrl', () => {
    renderMessageBubble({
      role: 'user',
      imageUrl: '/api/conversations/c1/attachments/a1',
      content: 'Olha esta foto',
    })

    expect(screen.getByTestId('private-image')).toHaveTextContent(
      '/api/conversations/c1/attachments/a1'
    )
    expect(screen.getByText('Olha esta foto')).toBeInTheDocument()
  })

  it('should not render an empty text bubble for an image-only message', () => {
    renderMessageBubble({
      role: 'user',
      imageUrl: '/api/conversations/c1/attachments/a1',
      content: '',
    })

    expect(screen.getByTestId('private-image')).toBeInTheDocument()
    expect(screen.queryByRole('paragraph')).toBeNull()
  })
})

describe('MessageBubble - memoization', () => {
  it('should not read message.content again when a sibling draft message changes', async () => {
    // getter em vez de instrumentação no componente: só incrementa se a
    // função de render correr mesmo, o que memo() deve evitar aqui.
    let contentReads = 0
    const trackedMessage = buildMessage({ id: 'old' })
    Object.defineProperty(trackedMessage, 'content', {
      get() {
        contentReads += 1
        return 'Mensagem antiga'
      },
    })

    function Harness() {
      const [draft, setDraft] = useState('')
      return (
        <div>
          <button onClick={() => setDraft((value) => `${value}x`)}>append</button>
          <MessageBubble message={trackedMessage} />
          <MessageBubble
            message={buildMessage({ id: 'draft', role: 'assistant', content: draft })}
          />
        </div>
      )
    }

    const user = userEvent.setup()
    render(<Harness />)
    const readsAfterMount = contentReads

    await user.click(screen.getByRole('button', { name: 'append' }))
    await user.click(screen.getByRole('button', { name: 'append' }))

    expect(contentReads).toBe(readsAfterMount)
  })
})
