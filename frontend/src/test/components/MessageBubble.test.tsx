/**
 * Testes do MessageBubble — componente de apresentação.
 * Verifica layout por role (user vs assistant), conteúdo visível e timestamp.
 * formatAssistantContent é exercitado via render real (sem mock).
 */

import { render, screen } from '@testing-library/react';
import { MessageBubble } from '@/components/chat/MessageBubble';
import type { MessageResponse } from '@/types/api';
import { formatMessageTime } from '@/lib/format-date';

/**
 * Constantes da fixture
 */
const FIXTURE_DATE = '2026-07-11T14:30:00';
const FIXTURE_ID = 'msg-001';
const FIXTURE_IMAGE_URL = null;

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
  };
}

/**
 * Renderiza MessageBubble e devolve a message passada (para asserts).
 */
function renderMessageBubble(messageOverrides?: Partial<MessageResponse>) {
  const message = buildMessage(messageOverrides);
  render(<MessageBubble message={message} />);
  return { message };
}

describe('MessageBubble - role user', () => {
  it('should renders user content in the bubble', () => {
    renderMessageBubble({ role: 'user', content: 'Texto do utilizador' });

    expect(screen.getByText('Texto do utilizador')).toBeInTheDocument();
  });

  it('should does not render assistant avatar for the user messages', () => {
    // Arrange
    renderMessageBubble({ role: 'user' });

    // Assert
    expect(screen.queryByRole('img', { name: 'Claude' })).toBeNull();
  });

  it('should renders formatted timestamp below user bubble', () => {
    // Arrange
    renderMessageBubble({ role: 'user', createdAt: FIXTURE_DATE });

    // Assert
    expect(screen.getByText(formatMessageTime(FIXTURE_DATE))).toBeInTheDocument();
  });
});

describe('MessageBubble - role assistant', () => {
  it('should renders assistant avatar with alt Claude', () => {
    // Arrange
    renderMessageBubble({ role: 'assistant' });

    // Assert
    expect(screen.getByRole('img', { name: 'Claude' })).toBeInTheDocument();
    expect(screen.getByRole('img', { name: 'Claude' })).toHaveAttribute('alt', 'Claude');
  });

  it('should renders assistant content as a plain text', () => {
    // Arrange
    renderMessageBubble({
      role: 'assistant',
      content: 'Resposta do Claude',
    });

    // Assert
    expect(screen.getByText('Resposta do Claude')).toBeInTheDocument();
  });

  it('should strips markdown heading markers from assistant content', () => {
    // Arrange
    renderMessageBubble({
      role: 'assistant',
      content: '# Título\n\nParágrafo normal',
    });

    // Assert
    expect(screen.getByText(/Título/)).toBeInTheDocument();
    expect(screen.queryByText('# Título')).toBeNull();
    expect(screen.getByText(/Parágrafo normal/)).toBeInTheDocument();
  });

  it('should preserves newlines in assistant content (whitespace-pre-wrap)', () => {
    // Arrange
    renderMessageBubble({
      role: 'assistant',
      content: 'Linha 1\nLinha 2',
    });

    // Assert
    const paragraph = screen.getByText(/Linha 1/);
    expect(paragraph).toHaveClass('whitespace-pre-wrap');
    expect(paragraph.textContent).toContain('Linha 2');
  });

  it('should renders formatted timestamp below assistant bubble', () => {
    // Arrange
    renderMessageBubble({ role: 'assistant', createdAt: FIXTURE_DATE });

    // Assert
    expect(screen.getByText(formatMessageTime(FIXTURE_DATE))).toBeInTheDocument();
  });
});

describe('MessageBubble - layout / visual contract', () => {
  it('should aligns user bubble to the right', () => {
    // Arrange
    renderMessageBubble({ role: 'user', content: 'Alinhado à direita' });

    // Assert
    const wrapper = screen.getByText('Alinhado à direita').closest('.items-end');
    expect(wrapper).not.toBeNull();
  });

  it('should assistant block is left aligned with avatar + text column', () => {
    // Arrange
    renderMessageBubble({ role: 'assistant' });

    // Assert
    const avatar = screen.getByRole('img', { name: 'Claude' });
    expect(avatar.parentElement).toHaveClass('flex');
  });
});
