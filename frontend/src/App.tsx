/**
 * Raiz da aplicação: layout sidebar + painel de chat, arranque de dados
 */
import { useChatStore } from '@/stores/chat-store'
import { useEffect } from 'react'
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

  useEffect(() => {
    loadConversations()
  }, [loadConversations])

  return (
    <div className="flex h-screen bg-app-background text-text-primary">
      <Sidebar />
      <main className="chat-panel-bg flex min-h-0 min-w-0 flex-1 flex-col">
        {/* Bloco de erros (transversal) */}
        {error ? (
          <div className="shrink-0 px-7 pt-3">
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
