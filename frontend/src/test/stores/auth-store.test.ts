import type { AuthChangeEvent, Session } from '@supabase/supabase-js'

import { useAuthStore } from '@/stores/auth-store'
import { useChatStore } from '@/stores/chat-store'

type AuthStateChangeCallback = (event: AuthChangeEvent, session: Session | null) => void

const authMocks = vi.hoisted(() => ({
  getSession: vi.fn(),
  onAuthStateChange: vi.fn(),
  signInWithPassword: vi.fn(),
  signOut: vi.fn(),
  unsubscribe: vi.fn(),
}))

vi.mock('@/lib/supabase', () => ({
  supabase: {
    auth: {
      getSession: authMocks.getSession,
      onAuthStateChange: authMocks.onAuthStateChange,
      signInWithPassword: authMocks.signInWithPassword,
      signOut: authMocks.signOut,
    },
  },
}))

const originalChatReset = useChatStore.getState().reset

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
    isSigningIn: false,
    error: null,
  })
  useChatStore.setState({
    reset: originalChatReset,
  })

  vi.clearAllMocks()
  authMocks.getSession.mockResolvedValue({
    data: { session: null },
    error: null,
  })
  authMocks.onAuthStateChange.mockImplementation((_callback: AuthStateChangeCallback) => ({
    data: {
      subscription: {
        unsubscribe: authMocks.unsubscribe,
      },
    },
  }))
  authMocks.signOut.mockResolvedValue({
    error: null,
  })
})

describe('initialize', () => {
  it('should restores the existing Supabase session', async () => {
    const session = buildSession()
    authMocks.getSession.mockResolvedValue({
      data: { session },
      error: null,
    })

    await useAuthStore.getState().initialize()

    expect(useAuthStore.getState().session).toEqual(session)
  })

  it('should updates the store when Supabase emits an auth change', async () => {
    const session = buildSession()
    let listener: AuthStateChangeCallback | undefined
    authMocks.onAuthStateChange.mockImplementation((callback: AuthStateChangeCallback) => {
      listener = callback
      return {
        data: {
          subscription: {
            unsubscribe: authMocks.unsubscribe,
          },
        },
      }
    })

    await useAuthStore.getState().initialize()

    listener?.('SIGNED_IN', session)

    expect(useAuthStore.getState().session).toEqual(session)
  })

  it('should unsubscribe the auth listener when destroyed', async () => {
    await useAuthStore.getState().initialize()

    useAuthStore.getState().destroy()

    expect(authMocks.unsubscribe).toHaveBeenCalledOnce()
  })
})

describe('signIn', () => {
  it('should stores the session for valid credentials', async () => {
    const session = buildSession()
    authMocks.signInWithPassword.mockResolvedValue({
      data: { session, user: session.user },
      error: null,
    })

    await useAuthStore.getState().signIn(' user@example.com ', 'secret-password')

    expect(useAuthStore.getState().session).toEqual(session)
  })

  it('should normalize the email before calling Supabase', async () => {
    const session = buildSession()
    authMocks.signInWithPassword.mockResolvedValue({
      data: { session, user: session.user },
      error: null,
    })

    await useAuthStore.getState().signIn(' user@example.com ', 'secret-password')

    expect(authMocks.signInWithPassword).toHaveBeenCalledWith({
      email: 'user@example.com',
      password: 'secret-password',
    })
  })

  it('should shows a generic message for invalid credentials', async () => {
    authMocks.signInWithPassword.mockResolvedValue({
      data: { session: null, user: null },
      error: new Error('Invalid login credentials'),
    })

    await useAuthStore.getState().signIn('user@example.com', 'wrong-password')

    expect(useAuthStore.getState().error).toBe('O email ou a palavra-passe estão incorretos.')
  })
})

describe('signOut', () => {
  it('should clears the chat before signing out', async () => {
    const reset = vi.fn()
    useChatStore.setState({ reset })

    await useAuthStore.getState().signOut()

    expect(reset).toHaveBeenCalledOnce()
  })

  it('should removes the session after a successful sign out', async () => {
    useAuthStore.setState({ session: buildSession() })

    await useAuthStore.getState().signOut()

    expect(useAuthStore.getState().session).toBeNull()
  })
})
