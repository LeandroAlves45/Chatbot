/**
 * Barra lateral: logo, botão nova conversa, lista de conversas
 */
import { useState } from 'react'
import { useChatStore } from '@/stores/chat-store'
import { PlusIcon } from 'lucide-react'
import { ScrollArea } from '@/components/ui/scroll-area'
import { ConversationListItem } from '@/components/conversation/ConversationListItem'
import { Button } from '@/components/ui/button'
import { DeleteConversationDialog } from '@/components/conversation/DeleteConversationDialog'
import { toast } from 'sonner'
import { ApiError } from '@/services/api'

export function Sidebar() {
  const conversations = useChatStore((state) => state.conversations)
  const activeConversationId = useChatStore((state) => state.activeConversationId)
  const selectConversation = useChatStore((state) => state.selectConversation)
  const startNewConversation = useChatStore((state) => state.startNewConversation)
  const isLoadingConversations = useChatStore((state) => state.isLoadingConversations)
  const renameConversationAction = useChatStore((state) => state.renameConversation)
  const pendingDeleteIdAction = useChatStore((state) => state.deleteConversation)

  const [editingId, setEditingId] = useState<string | null>(null)
  const [editingValue, setEditingValue] = useState<string>('')
  const [pendingDeleteId, setPendingDeleteId] = useState<string | null>(null)

  function handleNewConversation() {
    startNewConversation()
  }

  function handleRenameStart(id: string, currentTitle: string) {
    setEditingId(id)
    setEditingValue(currentTitle)
  }

  async function handleRenameConfirm() {
    if (!editingValue.trim()) return
    try {
      await renameConversationAction(editingId!, editingValue.trim())
    } catch (error) {
      toast.error(
        error instanceof ApiError
          ? error.message
          : 'Não foi possível renomear a conversa. Tente novamente.'
      )
    } finally {
      setEditingId(null)
    }
  }

  async function handleDeleteConfirm() {
    const titleDeleted = conversations.find((conv) => conv.id === pendingDeleteId)?.title
    try {
      await pendingDeleteIdAction(pendingDeleteId!)
      toast.success(`Conversa "${titleDeleted}" apagada com sucesso.`)
    } catch (error) {
      toast.error(
        error instanceof ApiError
          ? error.message
          : 'Não foi possível apagar a conversa. Tente novamente.'
      )
    }
    setPendingDeleteId(null)
  }

  return (
    <aside className="flex w-70 shrink-0 flex-col bg-surface border-r border-border-subtle">
      {/* Header */}
      <div className="flex items-center gap-2.5 px-5 pt-5 pb-4">
        <img src="/logo.svg" alt="Claude Personal Assistant" className="h-[60px] w-[60px]" />
        <div>
          <p className="text-[18px] leading-tight font-semibold">Claude</p>
          <p className="text-[12px] text-text-muted tracking-wide">Personal Assistant</p>
        </div>
      </div>

      {/* Botão "Nova conversa" */}
      <div className="px-4 pb-4">
        <Button
          type="button"
          disabled={isLoadingConversations}
          className="h-10 w-full gap-2 rounded-[10px] bg-brand text-sm font-semibold text-app-background hover:bg-brand-hover"
          onClick={handleNewConversation}
        >
          <PlusIcon className="size-4" />
          Novo bate-papo
        </Button>
      </div>

      {/* Label de "Conversas" */}
      <p className="px-5 pb-2 text-[11px] font-semibold uppercase tracking-[0.08em] text-text-muted">
        Recent
      </p>

      {/* Lista de conversas */}
      <ScrollArea className="flex-1 px-2.5 pb-4">
        {conversations.map((conv) =>
          editingId === conv.id ? (
            <input
              key={conv.id}
              autoFocus
              value={editingValue}
              onChange={(e) => setEditingValue(e.target.value)}
              onBlur={handleRenameConfirm}
              onKeyDown={(e) => {
                if (e.key === 'Enter') handleRenameConfirm()
                if (e.key === 'Escape') setEditingId(null)
              }}
              className="w-full rounded-[10px] border border-brand/50 bg-surface-active px-3 py-2.5 text-[13.5px] font-medium text-text-primary outline-none"
            />
          ) : (
            <ConversationListItem
              key={conv.id}
              conversation={conv}
              isActive={conv.id === activeConversationId}
              onSelect={selectConversation}
              onRename={handleRenameStart}
              onRequestDelete={(id) => setPendingDeleteId(id)}
            />
          )
        )}
      </ScrollArea>

      <DeleteConversationDialog
        isOpen={pendingDeleteId !== null}
        conversationTitle={conversations.find((conv) => conv.id === pendingDeleteId)?.title ?? ''}
        onConfirm={handleDeleteConfirm}
        onCancel={() => setPendingDeleteId(null)}
      />
    </aside>
  )
}
