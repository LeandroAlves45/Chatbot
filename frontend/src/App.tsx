/**
 * Raiz da aplicação: layout sidebar + painel de chat, arranque de dados
 */
import { useChatStore } from '@/stores/chat-store'
import { useEffect, useState } from 'react'
import { MenuIcon } from 'lucide-react'
import { Sidebar } from '@/components/layout/Sidebar'
import { EmptyState } from '@/components/chat/EmptyState'
import { ChatHeader } from '@/components/chat/ChatHeader'
import { MessageList } from '@/components/chat/MessageList'
import { ChatInput } from '@/components/chat/ChatInput'
import { ErrorBanner } from '@/components/chat/ErrorBanner'
import { Toaster } from 'sonner'

function App() {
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
        {/* Botão hamburger: só em mobile, abre o drawer de conversas */}
        <button
          type="button"
          aria-label="Abrir lista de conversas"
          className="absolute left-3 top-2 z-20 flex h-10 w-10 items-center justify-center rounded-[10px] text-text-muted transition-colors hover:bg-surface hover:text-text-primary md:hidden"
          onClick={() => setIsSidebarOpen(true)}
        >
          <MenuIcon className="size-5" />
        </button>

        {/* Bloco de erros (transversal) */}
        {error ? (
          <div className="shrink-0 pl-14 pr-4 pt-3 md:px-7">
            <ErrorBanner message={error} onDismiss={clearError} />
          </div>
        ) : null}

        {/* Conteúdo principal */}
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
      <Toaster theme="dark" position="bottom-right" richColors />
    </div>
  )
}

export default App
