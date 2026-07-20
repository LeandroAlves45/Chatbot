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
    <header className="relative flex h-14 shrink-0 items-center border-b border-border-subtle bg-surface/40 pl-14 pr-4 backdrop-blur-md md:px-7">
      <span
        aria-hidden="true"
        className="absolute inset-x-0 -bottom-px h-px bg-linear-to-r from-transparent via-brand/40 to-transparent"
      />
      <h1 className="text-[14.5px] font-semibold">{title}</h1>
    </header>
  )
}
