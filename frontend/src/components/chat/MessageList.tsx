/**
 * Lista de mensagens da conversa ativa + indicador de escrita + auto-scroll
 */

import { useChatStore } from '@/stores/chat-store'
import { useRef, useEffect } from 'react'
import { Skeleton } from '@/components/ui/skeleton'
import { TypingIndicator } from '@/components/chat/TypingIndicator'
import { MessageBubble } from '@/components/chat/MessageBubble'
import { Button } from '@/components/ui/button'

export function MessageList() {
  const messages = useChatStore((state) => state.messages)
  const isSendingMessage = useChatStore((state) => state.isSending)
  const isLoadingMessages = useChatStore((state) => state.isLoadingMessages)
  const nextMessagesBefore = useChatStore((state) => state.nextMessagesBefore)
  const loadPreviousMessages = useChatStore((state) => state.loadPreviousMessages)
  const isLoadingPreviousMessages = useChatStore((state) => state.isLoadingPreviousMessages)

  const bottomRef = useRef<HTMLDivElement>(null)
  const scrollContainerRef = useRef<HTMLDivElement>(null)
  const isNearBottomRef = useRef(true)
  const isPrependingRef = useRef(false)

  async function handleLoadPreviousMessages(): Promise<void> {
    const container = scrollContainerRef.current
    const previousScrollHeight = container?.scrollHeight ?? 0

    isPrependingRef.current = true
    await loadPreviousMessages()

    requestAnimationFrame(() => {
      const currentContainer = scrollContainerRef.current

      if (currentContainer) {
        currentContainer.scrollTop += currentContainer.scrollHeight - previousScrollHeight
      }

      isPrependingRef.current = false
    })
  }

  function handleScroll(): void {
    const container = scrollContainerRef.current

    if (!container) return

    const distanceFromBottom = container.scrollHeight - container.scrollTop - container.clientHeight

    isNearBottomRef.current = distanceFromBottom <= 80
  }

  const lastMessage = messages.at(-1)

  // Auto-scroll: em chat, a mensagem nova tem que ficar visível o utilizador
  // rolar. Dispara quando chegar mensagem ou o indicador aparece.
  useEffect(() => {
    if (isPrependingRef.current || !isNearBottomRef.current) return

    bottomRef.current?.scrollIntoView({
      behavior: isSendingMessage ? 'auto' : 'smooth',
      block: 'end',
    })
  }, [messages.length, lastMessage?.content, isSendingMessage])

  return (
    <div
      ref={scrollContainerRef}
      className="flex-1 overflow-y-auto px-4 pt-8 pb-4 md:px-7"
      onScroll={handleScroll}
    >
      <div className="mx-auto flex max-w-190 flex-col gap-7">
        {nextMessagesBefore ? (
          <Button
            type="button"
            variant="ghost"
            disabled={isLoadingPreviousMessages}
            onClick={() => void handleLoadPreviousMessages()}
          >
            {isLoadingPreviousMessages ? 'A carregar...' : 'Carregar mensagens anteriores'}
          </Button>
        ) : null}
        {isLoadingMessages ? (
          <div className="flex flex-col gap-3">
            {Array.from({ length: 3 }).map((_, index) => (
              <Skeleton key={index} className="h-20 w-full rounded-[12px]" />
            ))}
          </div>
        ) : (
          messages.map((msg) => <MessageBubble key={msg.id} message={msg} />)
        )}
        {isSendingMessage ? (
          <div className="flex items-center gap-2">
            <TypingIndicator />
          </div>
        ) : null}
        <div ref={bottomRef} />
      </div>
    </div>
  )
}
