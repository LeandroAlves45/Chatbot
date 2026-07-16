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
      <button
        className={cn(
          'flex w-full flex-col gap-0.5 rounded-[10px] py-2.5 pl-3 pr-16 text-left',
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

      <div className="absolute right-2 top-1/2 flex -translate-y-1/2 gap-1 opacity-0 group-hover:opacity-100">
        <button
          aria-label="Renomear conversa"
          className="rounded-[6px] p-1.5 text-text-muted transition-colors hover:bg-white/10 hover:text-text-primary"
          onClick={(e) => {
            e.stopPropagation()
            onRename(conversation.id, conversation.title)
          }}
        >
          <PencilIcon className="size-3.5" />
        </button>
        <button
          aria-label="Apagar conversa"
          className="rounded-[6px] p-1.5 text-text-muted transition-colors hover:bg-red-500/15 hover:text-red-400"
          onClick={(e) => {
            e.stopPropagation()
            onRequestDelete(conversation.id)
          }}
        >
          <TrashIcon className="size-3.5" />
        </button>
      </div>
    </div>
  )
}
