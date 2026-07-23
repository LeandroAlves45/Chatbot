/**
 * Barra lateral: logo, botão nova conversa, lista de conversas
 */
import { useEffect, useState } from 'react'
import { useChatStore } from '@/stores/chat-store'
import { PlusIcon, LogOutIcon } from 'lucide-react'
import { ScrollArea } from '@/components/ui/scroll-area'
import { ConversationListItem } from '@/components/conversation/ConversationListItem'
import { Button } from '@/components/ui/button'
import { DeleteConversationDialog } from '@/components/conversation/DeleteConversationDialog'
import { useAuthStore } from '@/stores/auth-store'
import { toast } from 'sonner'
import { ApiError } from '@/services/api'

export interface SidebarContentProps {
  onClose?: () => void
}

/**
 * Contém as ações e o conteúdo partilhados pelas superfícies desktop e mobile.
 */
function SidebarContent({ onClose }: SidebarContentProps) {
  const conversations = useChatStore((state) => state.conversations)
  const activeConversationId = useChatStore((state) => state.activeConversationId)
  const selectConversation = useChatStore((state) => state.selectConversation)
  const startNewConversation = useChatStore((state) => state.startNewConversation)
  const isLoadingConversations = useChatStore((state) => state.isLoadingConversations)
  const renameConversationAction = useChatStore((state) => state.renameConversation)
  const pendingDeleteIdAction = useChatStore((state) => state.deleteConversation)
  const signOut = useAuthStore((state) => state.signOut)

  const [editingId, setEditingId] = useState<string | null>(null)
  const [editingValue, setEditingValue] = useState<string>('')
  const [pendingDeleteId, setPendingDeleteId] = useState<string | null>(null)

  function handleNewConversation() {
    startNewConversation()
    onClose?.()
  }

  function handleSelectConversation(id: string) {
    selectConversation(id)
    onClose?.()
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

  async function handleSignOut() {
    const didSignOut = await signOut()

    if (!didSignOut) {
      toast.error('Não foi possível terminar a sessão. Tente novamente.')
      return
    }

    onClose?.()
  }

  return (
    <div className="flex h-full flex-col">
      <aside
        className={`fixed inset-y-0 left-0 z-40 flex w-70 shrink-0 flex-col border-r border-border-subtle bg-surface/85 shadow-[4px_0_32px_rgba(0,0,0,0.25)] backdrop-blur-xl transition-transform duration-200 motion-reduce:transition-none md:static md:translate-x-0 ${
          isOpen ? 'translate-x-0' : '-translate-x-full'
        }`}
      >
        {/* Header */}
        <div className="flex items-center gap-2.5 px-5 pt-5 pb-4">
          <div className="hero-logo-glow">
            <img src="/logo.svg" alt="Claude Personal Assistant" className="relative h-15 w-15" />
          </div>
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
            className="h-10 w-full gap-2 rounded-[10px] bg-linear-to-r from-brand to-brand-secondary text-sm font-semibold text-app-background shadow-[0_0_0_rgba(45,212,191,0)] transition-shadow hover:shadow-[0_0_20px_rgba(45,212,191,0.35)]"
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
                onSelect={handleSelectConversation}
                onRename={handleRenameStart}
                onRequestDelete={(id) => setPendingDeleteId(id)}
              />
            )
          )}
        </ScrollArea>

        {/* Botão de Logout */}
        <div className="border-t border-border-subtle p-3">
          <Button
            type="button"
            variant="ghost"
            className="h-11 w-full justify-start gap-2 rounded-[10px] text-text-muted hover:bg-surface-active hover:text-text-primary"
            onClick={handleSignOut}
          >
            <LogOutIcon className="size-4" aria-hidden="true" />
            Terminar sessão
          </Button>
        </div>

        <DeleteConversationDialog
          isOpen={pendingDeleteId !== null}
          conversationTitle={conversations.find((conv) => conv.id === pendingDeleteId)?.title ?? ''}
          onConfirm={handleDeleteConfirm}
          onCancel={() => setPendingDeleteId(null)}
        />
      </aside>
    </div>
  )
}


/**
 * Sidebar desktop e dialog mobile partilham o mesmo conteúdo sem duplicar estado.
 */
export function Sidebar({ isOpen = false, onClose }: SidebarProps) {
  const dialogRef = useRef<HTMLDialogElement>(null)

  useEffect(() => {
    const dialog = dialogRef.current
    if (!dialog) return

    if (isOpen && !dialog.open) {
      dialog.showModal()
    } else if (!isOpen && dialog.open) {
      dialog.close()
    }
  }, [isOpen])

  useEffect(() => {
    const desktopMedia = window.matchMedia('(min-width: 768px)')

    function closeMobileDialogOnDesktop(event: MediaQueryListEvent): void {
      if (event.matches) {
        onClose?.()
      }
    }

    desktopMedia.addEventListener('change', closeMobileDialogOnDesktop)

    return () => {
      desktopMedia.removeEventListener('change', closeMobileDialogOnDesktop)
    }
  }, [onClose])

  return (
    <>
      <aside
        aria-label="Conversas"
        className="hidden w-70 shrink-0 flex-col border-r border-border-subtle bg-surface/85 md:flex"
      >
        <SidebarContent onClose={onClose} />
      </aside>

      <dialog
        ref={dialogRef}
        aria-label="Conversas"
        className="m-0 h-dvh w-70 max-w-none border-0 bg-surface p-0 text-text-primary backdrop:bg-black/50 md:hidden"
        onCancel={(event) => {
          event.preventDefault()
          onClose?.()
        }}
        onClose={() => {
          // Evita voltar a atualizar o estado quando o efeito fechou o dialog
          // porque isOpen já passou para false.
          if (isOpen) {
            onClose?.()
          }
        }}
      >
        <SidebarContent onClose={onClose} />
      </dialog>
    </>
  )
}
