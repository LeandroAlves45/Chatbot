import type { Session } from '@supabase/supabase-js'
import { render, screen } from '@testing-library/react'

import App from '@/App'
import { useAuthStore } from '@/stores/auth-store'
import { useChatStore } from '@/stores/chat-store'

vi.mock('@/components/auth/LoginPage', () => ({
  LoginPage: () => <div>Login View</div>,
}))

vi.mock('@/components/chat/EmptyState', () => ({
  EmptyState: () => <div>Chat View</div>,
}))
vi.mock('@/components/chat/ChatHeader', () => ({ ChatHeader: () => null }))
vi.mock('@/components/chat/ChatInput', () => ({ ChatInput: () => null }))
vi.mock('@/components/chat/ErrorBanner', () => ({ ErrorBanner: () => null }))
vi.mock('@/components/chat/MessageList', () => ({ MessageList: () => null }))
vi.mock('@/components/layout/Sidebar', () => ({ Sidebar: () => null }))
vi.mock('sonner', () => ({ Toaster: () => null }))

function buildSession(): Session {
  return {
    access_token: 'test-access-token',
    token_type: 'bearer',
    expires_in: 3600,
    expires_at: 2_000_000_000,
    refresh_token: 'test-refresh-token',
    user: {
      id: '11111111-1111-1111-1111-111111111111',
      app_metadata: {},
      user_metadata: {},
      aud: 'authenticated',
      created_at: '2026-07-18T00:00:00Z',
    },
  }
}

beforeEach(() => {
  useAuthStore.getState().destroy()
  useAuthStore.setState({
    session: null,
    isInitializing: true,
    error: null,
    initialize: vi.fn().mockResolvedValue(undefined),
    destroy: vi.fn(),
  })
  useChatStore.setState({
    activeConversationId: null,
    loadConversations: vi.fn().mockResolvedValue(undefined),
  })
})

describe('App authentication gate', () => {
  it('should shows a neutral state while the session is loading', () => {
    render(<App />)

    expect(screen.getByText('A verificar sessão...')).toBeInTheDocument()
  })

  it('should shows the login when there is no session', async () => {
    useAuthStore.setState({ isInitializing: false })

    render(<App />)

    expect(screen.getByText('Login View')).toBeInTheDocument()
  })

  it('should shows the chat only for an authenticated session', async () => {
    useAuthStore.setState({
      isInitializing: false,
      session: buildSession(),
    })

    render(<App />)

    // findByText: o AuthenticatedChat é carregado via React.lazy, pelo que o
    // primeiro render mostra o fallback do Suspense até o módulo resolver
    expect(await screen.findByText('Chat View')).toBeInTheDocument()
  })
})
