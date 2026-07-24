/**
 * Ecrã sem conversa selecionada (1b do design).
 * Enviar daqui cria uma nova conversa e envia logo a primeira mensagem.
 */
import { useChatStore } from '@/stores/chat-store'
import { ChatInput } from '@/components/chat/ChatInput'

export function EmptyState() {
  const createConversation = useChatStore((state) => state.createConversation)
  const sendMessage = useChatStore((state) => state.sendMessage)
  const isSendingMessage = useChatStore((state) => state.isSending)

  /**
   * Cria a conversa com um título determinístico quando não existe texto.
   */
  async function handleFirstMessage(content: string): Promise<void> {
    const normalized = content.trim()
    // Título: primeiras palavras da mensagem ou primeiros 40 caracteres
    const title =
      normalized.length === 0
        ? 'Nova conversa com imagem'
        : normalized.length > 40
          ? `${normalized.slice(0, 40)}...`
          : normalized

    // Criar conversa e enviar mensagem
    await createConversation(title)
    await sendMessage(normalized)
  }

  return (
    <div className="flex flex-1 flex-col items-center justify-center px-4 md:px-7">
      <div className="flex w-full max-w-160 -translate-y-8 flex-col items-center gap-6">
        <div className="hero-logo-glow">
          <img src="/logo.svg" alt="Claude Personal Assistant" className="relative h-30 w-30" />
        </div>
        <div className="text-center">
          <h1 className="text-[26px] font-semibold tracking-tight">Como posso ajudar-te hoje?</h1>
          <p className="mt-2 text-[14.5px] text-text-muted">
            Começa uma nova conversa ou escolhe uma das conversas recentes.
          </p>
        </div>
        <ChatInput onSend={handleFirstMessage} isDisabled={isSendingMessage} />
      </div>
    </div>
  )
}
