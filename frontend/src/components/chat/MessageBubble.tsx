/**
 * Uma mensagem: bolha (user) ou avatar + texto (assistant)
 */
import { memo } from 'react'
import type { MessageResponse } from '@/types/api'
import { formatMessageTime } from '@/lib/format-date'
import { formatAssistantContent } from '@/lib/format-message-content'
import { PrivateImage } from '@/components/chat/PrivateImage'

export interface MessageBubbleProps {
  message: MessageResponse
}

export const MessageBubble = memo(function MessageBubble({ message }: MessageBubbleProps) {
  if (message.role === 'user') {
    return (
      <div className="flex flex-col items-end gap-1.5 animate-in fade-in slide-in-from-bottom-2 duration-300">
        <div className="flex max-w-[88%] flex-col gap-2 rounded-[14px] rounded-br-lg border border-border-subtle bg-surface-raised px-4 py-3 text-[14.5px] leading-relaxed md:max-w-[78%]">
          {message.imageUrl ? (
            <PrivateImage key={message.imageUrl} imageUrl={message.imageUrl} />
          ) : null}
          {message.content.length > 0 ? (
            <p className="whitespace-pre-wrap">{message.content}</p>
          ) : null}
        </div>
        <span className="pr-1 text-[11px] text-text-muted">
          {formatMessageTime(message.createdAt)}
        </span>
      </div>
    )
  }

  if (message.role === 'assistant') {
    return (
      <div className="flex items-start gap-3 animate-in fade-in slide-in-from-bottom-2 duration-300">
        <img src="/logo.svg" alt="Claude" className="mt-0.5 h-10 w-10 shrink-0" />
        <div className="flex min-w-0 flex-col gap-1.5">
          {/* Whitespace-pre-wrap: Claude devolve texto com espaços em branco */}
          <p className="whitespace-pre-wrap text-[14.5px] leading-[1.65] text-text-assistant">
            {formatAssistantContent(message.content)}
          </p>
          <span className="text-[11px] text-text-muted">
            {formatMessageTime(message.createdAt)}
          </span>
        </div>
      </div>
    )
  }
})
