/**
 * Item da lista de conversas
 */
import type { ConversationResponse } from '@/types/api'
import { cn } from '@/lib/utils'
import { formatRelativeTime } from '@/lib/format-date'
import { PencilIcon, TrashIcon } from 'lucide-react'
export interface ConversationListItemProps {
  conversation: ConversationResponse
  onRename: (id: string, currentTitle: string) => void
  onRequestDelete: (id: string) => void
  isActive: boolean
  onSelect: (id: string) => void
}

export function ConversationListItem({
  conversation,
  isActive,
  onSelect,
  onRename,
  onRequestDelete,
}: ConversationListItemProps) {
  return (
    <div className={cn('group relative flex w-full items-center rounded-[10px]')}>
      {isActive ? (
        <span
          aria-hidden="true"
          className="absolute left-0 top-1/2 h-5 w-1 -translate-y-1/2 rounded-full bg-linear-to-b from-brand to-brand-secondary"
        />
      ) : null}
      <button
        className={cn(
          'flex w-full flex-col gap-0.5 rounded-[10px] py-2.5 pl-3 pr-22 text-left md:pr-16',
          isActive ? 'bg-surface-active' : 'hover:bg-white/5'
        )}
        onClick={() => onSelect(conversation.id)}
      >
        <span
          className={cn(
            'truncate text-[13.5px] font-medium',
            isActive ? 'text-text-primary' : 'text-text-secondary'
          )}
        >
          {conversation.title}
        </span>
        <span className={cn('text-[11.5px]', isActive ? 'text-brand' : 'text-text-muted')}>
          {formatRelativeTime(conversation.updatedAt)}
        </span>
      </button>

      {/*
        Mobile: sem hover, botões ficam sempre visíveis (touch target 44x44).
        Desktop (md+): reveal só no hover do item, como antes.
      */}
      <div className="absolute right-1.5 top-1/2 flex -translate-y-1/2 gap-0.5 opacity-100 md:right-2 md:gap-1 md:opacity-0 md:group-hover:opacity-100">
        <button
          aria-label="Renomear conversa"
          className="flex h-11 w-11 items-center justify-center rounded-[6px] text-text-muted transition-colors hover:bg-white/10 hover:text-text-primary md:h-auto md:w-auto md:p-1.5"
          onClick={(e) => {
            e.stopPropagation()
            onRename(conversation.id, conversation.title)
          }}
        >
          <PencilIcon className="size-4 md:size-3.5" />
        </button>
        <button
          aria-label="Apagar conversa"
          className="flex h-11 w-11 items-center justify-center rounded-[6px] text-text-muted transition-colors hover:bg-red-500/15 hover:text-red-400 md:h-auto md:w-auto md:p-1.5"
          onClick={(e) => {
            e.stopPropagation()
            onRequestDelete(conversation.id)
          }}
        >
          <TrashIcon className="size-4 md:size-3.5" />
        </button>
      </div>
    </div>
  )
}
