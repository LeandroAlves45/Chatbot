/**
 * Aplicação de chat montada apenas depois de a autenticação estar concluída.
 *
 * Export default obrigatório: este módulo é carregado via React.lazy em App.tsx,
 * criando um chunk separado que só é descarregado após o login.
 */
import { useEffect, useState } from 'react'
import { MenuIcon } from 'lucide-react'

import { useChatStore } from '@/stores/chat-store'
import { Sidebar } from '@/components/layout/Sidebar'
import { EmptyState } from '@/components/chat/EmptyState'
import { ChatHeader } from '@/components/chat/ChatHeader'
import { MessageList } from '@/components/chat/MessageList'
import { ChatInput } from '@/components/chat/ChatInput'
import { ErrorBanner } from '@/components/chat/ErrorBanner'

export default function AuthenticatedChat() {
  const activeConversationId = useChatStore((state) => state.activeConversationId)
  const loadConversations = useChatStore((state) => state.loadConversations)
  const sendMessage = useChatStore((state) => state.sendMessage)
  const isSendingMessage = useChatStore((state) => state.isSending)
  const error = useChatStore((state) => state.error)
  const clearError = useChatStore((state) => state.clearError)

  // Drawer mobile: em md+ a sidebar é fixa e este estado é ignorado
  const [isSidebarOpen, setIsSidebarOpen] = useState(false)

  useEffect(() => {
    loadConversations()
  }, [loadConversations])

  return (
    <div className="flex h-dvh bg-app-background text-text-primary">
      <Sidebar isOpen={isSidebarOpen} onClose={() => setIsSidebarOpen(false)} />
      <main className="chat-panel-bg relative flex min-h-0 min-w-0 flex-1 flex-col">
        <button
          type="button"
          aria-label="Abrir lista de conversas"
          aria-haspopup="dialog"
          aria-expanded={isSidebarOpen}
          className="absolute left-3 top-2 z-20 flex h-10 w-10 items-center justify-center rounded-[10px] text-text-muted transition-colors hover:bg-surface hover:text-brand md:hidden"
          onClick={() => setIsSidebarOpen(true)}
        >
          <MenuIcon className="size-5" aria-hidden="true" />
        </button>

        {error ? (
          <div className="shrink-0 pl-14 pr-4 pt-3 md:px-7">
            <ErrorBanner message={error} onDismiss={clearError} />
          </div>
        ) : null}

        {activeConversationId ? (
          <>
            <ChatHeader />
            <MessageList />
            <ChatInput onSend={sendMessage} isDisabled={isSendingMessage} />
          </>
        ) : (
          <EmptyState />
        )}
      </main>
    </div>
  )
}
