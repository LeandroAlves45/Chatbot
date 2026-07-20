/**
 * Raiz da aplicação: gate de autenticação + carregamento diferido do chat
 */
import { lazy, Suspense, useEffect } from 'react'
import { LoginPage } from '@/components/auth/LoginPage'
import { useAuthStore } from '@/stores/auth-store'
import { Toaster } from 'sonner'

// Code-split: o chunk do chat (Sidebar, MessageList, ChatInput, ...) só é
// descarregado quando existe sessão — visitantes não autenticados recebem
// apenas o LoginPage no bundle inicial.
const AuthenticatedChat = lazy(() => import('@/components/chat/AuthenticatedChat'))

/**
 * Apresenta um estado neutro enquanto o SDK restaura a sessão persistida.
 */
function AuthenticationLoadingState() {
  return (
    <main
      aria-live="polite"
      aria-busy="true"
      className="chat-panel-bg flex min-h-dvh items-center justify-center text-sm text-text-muted"
    >
      A verificar sessão...
    </main>
  )
}

function App() {
  const session = useAuthStore((state) => state.session)
  const isInitializing = useAuthStore((state) => state.isInitializing)
  const initialize = useAuthStore((state) => state.initialize)
  const destroy = useAuthStore((state) => state.destroy)

  useEffect(() => {
    void initialize()
    return destroy
  }, [initialize, destroy])

  let content

  if (isInitializing) {
    content = <AuthenticationLoadingState />
  } else if (session === null) {
    content = <LoginPage />
  } else {
    content = (
      <Suspense fallback={<AuthenticationLoadingState />}>
        <AuthenticatedChat />
      </Suspense>
    )
  }

  return (
    <>
      {content}
      <Toaster theme="dark" position="bottom-right" richColors />
    </>
  )
}

export default App
