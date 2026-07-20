import type { Session } from '@supabase/supabase-js'
import { create } from 'zustand'

import { supabase } from '@/lib/supabase'
import { useChatStore } from '@/stores/chat-store'

const INVALID_CREDENTIALS_MESSAGE = 'O email ou a palavra-passe estão incorretos.'
const AUTHENTICATION_ERROR_MESSAGE = 'Não foi possível concluir a autenticação. Tenta novamente'

let unsubscribeFromAuthState: (() => void) | null = null

/**
 * Estado de operações da sessão Supabase usadas na interface.
 */
export interface AuthState {
  destroy: () => void
  session: Session | null
  isInitializing: boolean
  isSigningIn: boolean
  error: string | null
  initialize: () => Promise<void>
  signIn: (email: string, password: string) => Promise<boolean>
  signOut: () => Promise<boolean>
  clearError: () => void
}

/**
 * Store global de autenticação.
 *
 * Mantém a sessão separada do chat para que autenticação e dados de domínio não fiquem
 * acoplados. O SDK continua responsável pela persistência e renovação do token.
 */
export const useAuthStore = create<AuthState>((set) => ({
  session: null,
  isInitializing: true,
  isSigningIn: false,
  error: null,

  initialize: async () => {
    if (unsubscribeFromAuthState !== null) return

    set({ isInitializing: true, error: null })

    const { data: authListener } = supabase.auth.onAuthStateChange((_event, session) => {
      set({ session, isInitializing: false })
    })

    unsubscribeFromAuthState = () => authListener.subscription.unsubscribe()

    const { data, error } = await supabase.auth.getSession()

    if (error) {
      set({ session: null, isInitializing: false, error: AUTHENTICATION_ERROR_MESSAGE })
      return
    }

    set({ session: data.session, isInitializing: false })
  },

  destroy: () => {
    unsubscribeFromAuthState?.()
    unsubscribeFromAuthState = null
  },

  signIn: async (email, password) => {
    set({ isSigningIn: true, error: null })

    const { data, error } = await supabase.auth.signInWithPassword({
      email: email.trim(),
      password,
    })

    if (error || data.session === null) {
      set({
        session: null,
        isSigningIn: false,
        error: INVALID_CREDENTIALS_MESSAGE,
      })
      return false
    }

    set({ session: data.session, isSigningIn: false, error: null })
    return true
  },

  signOut: async () => {
    // Limpar primeiro impede que conteúdo privado permaneça visível se o pedido de logout
    // demorar. O stream ativo também é cancelado pelo reset do chat.
    useChatStore.getState().reset()

    const { error } = await supabase.auth.signOut()

    if (error) {
      set({ error: AUTHENTICATION_ERROR_MESSAGE })
      return false
    }

    set({ session: null, error: null })
    return true
  },

  clearError: () => set({ error: null }),
}))
