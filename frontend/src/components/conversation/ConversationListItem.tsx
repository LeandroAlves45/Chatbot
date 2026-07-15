/**
 * Item da lista de conversas
 */
import type { ConversationResponse } from '@/types/api'
import { cn } from '@/lib/utils'
import { formatRelativeTime } from '@/lib/format-date'

export interface ConversationListItemProps {
  conversation: ConversationResponse
  isActive: boolean
  onSelect: (id: string) => void
}

export function ConversationListItem({
  conversation,
  isActive,
  onSelect,
}: ConversationListItemProps) {
  return (
    <button
      className={cn(
        'flex w-full flex-col gap-0.5 rounded-[10px] px-3 py-2.5 text-left',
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
  )
}
