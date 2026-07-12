/**
 * Lista de mensagens da conversa ativa + indicador de escrita + auto-scroll
 */

import { useChatStore } from '@/stores/chat-store';
import { useRef, useEffect } from 'react';
import { Skeleton } from '@/components/ui/skeleton';
import { TypingIndicator } from '@/components/chat/TypingIndicator';
import { MessageBubble } from '@/components/chat/MessageBubble';

export function MessageList() {
  const messages = useChatStore(state => state.messages);
  const isSendingMessage = useChatStore(state => state.isSending);
  const isLoadingMessages = useChatStore(state => state.isLoadingMessages);

  const bottomRef = useRef<HTMLDivElement>(null);

  // Auto-scroll: em chat, a mensagem nova tem que ficar visível o utilizador
  // rolar. Dispara quando chegar mensagem ou o indicador aparece.
  useEffect(() => {
    bottomRef.current?.scrollIntoView({ behavior: 'smooth' });
  }, [messages, isSendingMessage]);

  return (
    <div className="flex-1 overflow-y-auto px-7 pt-8 pb-4">
      <div className="mx-auto flex max-w-[760px] flex-col gap-7">
        {isLoadingMessages ? (
          <div className="flex flex-col gap-3">
            {Array.from({ length: 3 }).map((_, index) => (
              <Skeleton key={index} className="h-[80px] w-full rounded-[12px]" />
            ))}
          </div>
        ) : (
          messages.map(msg => (
            <MessageBubble
              key={msg.id}
              message={msg}
            />
          ))
        )}
        {isSendingMessage ? (
          <div className="flex items-center gap-2">
            <TypingIndicator />
          </div>
        ) : null}
        <div ref={bottomRef} />
      </div>
    </div>
  );
}