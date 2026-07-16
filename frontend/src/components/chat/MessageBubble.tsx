/**
 * Uma mensagem: bolha (user) ou avatar + texto (assistant)
 */
import type { MessageResponse } from '@/types/api'
import { formatMessageTime } from '@/lib/format-date'
import { formatAssistantContent } from '@/lib/format-message-content'
import { Logo } from '@/components/Logo'

export interface MessageBubbleProps {
  message: MessageResponse
}

export function MessageBubble({ message }: MessageBubbleProps) {
  if (message.role === 'user') {
    return (
      <div className="flex flex-col items-end gap-1.5 animate-in fade-in slide-in-from-bottom-2 duration-300">
        <div className="max-w-[78%] rounded-[14px] rounded-br-lg border border-border-subtle bg-surface-raised px-4 py-3 text-[14.5px] leading-relaxed">
          {message.content}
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
        <Logo size={40} className="mt-0.5 shrink-0" label="Claude" />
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
}
