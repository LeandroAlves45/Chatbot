/**
 * Barra superior com o título da conversa ativa
 */
import { useChatStore } from '@/stores/chat-store'

export function ChatHeader() {
  const title = useChatStore(
    (state) =>
      state.conversations.find((conv) => conv.id === state.activeConversationId)?.title ?? ''
  )

  return (
    <header className="flex h-14 shrink-0 items-center border-b border-border-subtle pl-14 pr-4 md:px-7">
      <h1 className="text-[14.5px] font-semibold">{title}</h1>
    </header>
  )
}
