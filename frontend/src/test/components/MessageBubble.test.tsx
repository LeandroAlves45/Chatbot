/**
 * Testes do MessageBubble — componente de apresentação.
 * Verifica layout por role (user vs assistant), conteúdo visível e timestamp.
 * formatAssistantContent é exercitado via render real (sem mock).
 */

import { render, screen } from '@testing-library/react'
import { MessageBubble } from '@/components/chat/MessageBubble'
import type { MessageResponse } from '@/types/api'
import { formatMessageTime } from '@/lib/format-date'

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
