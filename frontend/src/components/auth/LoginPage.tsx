import { useState, type FormEvent } from 'react'
import { LogInIcon } from 'lucide-react'

import { Button } from '@/components/ui/button'
import { useAuthStore } from '@/stores/auth-store'

/**
 * Formulário mínimo de entrada para a conta pessoal criada no Supabase.
 * Não apresenta registo público, recuperação de password ou login social.
 */
export function LoginPage() {
  const signIn = useAuthStore((state) => state.signIn)
  const isSigningIn = useAuthStore((state) => state.isSigningIn)
  const error = useAuthStore((state) => state.error)
  const clearError = useAuthStore((state) => state.clearError)

  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    await signIn(email, password)
  }

  return (
    <main className="chat-panel-bg flex min-h-dvh items-center justify-center px-4 py-10 text-text-primary">
      <section
        aria-labelledby="login-title"
        className="w-full max-w-md rounded-[10px] border border-border-subtle bg-surface-raised p-6 shadow-2xl sm:p-8"
      >
        <div className="mb-7 flex flex-col items-center text-center">
          <img src="/logo.svg" alt="" width="80" height="80" className="mb-4 h-20 w-20" />
          <h1 id="login-title" className="text-2xl font-semibold tracking-tight">
            Claude Personal Assistant
          </h1>
          <p className="mt-2 text-sm text-text-muted">
            Inicia sessão para aceder às tuas conversas.
          </p>
        </div>

        <form className="flex flex-col gap-5" onSubmit={handleSubmit}>
          <div className="flex flex-col gap-2">
            <label htmlFor="email" className="text-sm font-medium text-text-secondary">
              Email
            </label>
            <input
              id="email"
              name="email"
              type="email"
              autoComplete="email"
              autoFocus
              required
              value={email}
              onChange={(event) => {
                setEmail(event.target.value)
                clearError()
              }}
              className="h-11 rounded-[10px] border border-border-subtle bg-surface px-3 text-text-primary outline-none transition-colors placeholder:text-text-muted focus:border-brand focus:ring-2 focus:ring-brand/20"
              placeholder="nome@exemplo.com"
            />
          </div>

          <div className="flex flex-col gap-2">
            <label htmlFor="password" className="text-sm font-medium text-text-secondary">
              Palavra-passe
            </label>
            <input
              id="password"
              name="password"
              type="password"
              autoComplete="current-password"
              required
              value={password}
              onChange={(event) => {
                setPassword(event.target.value)
                clearError()
              }}
              className="h-11 rounded-[10px] border border-border-subtle bg-surface px-3 text-text-primary outline-none transition-colors placeholder:text-text-muted focus:border-brand focus:ring-2 focus:ring-brand/20"
              placeholder="A tua palavra-passe"
            />
          </div>

          {error ? (
            <p
              role="alert"
              aria-live="polite"
              className="rounded-[10px] border border-red-400/20 bg-red-400/10 px-3 py-2.5 text-sm text-red-200"
            >
              {error}
            </p>
          ) : null}

          <Button
            type="submit"
            disabled={isSigningIn}
            className="h-11 w-full gap-2 rounded-[10px] bg-brand font-semibold text-app-background hover:bg-brand-hover"
          >
            <LogInIcon className="size-4" aria-hidden="true" />
            {isSigningIn ? 'A entrar...' : 'Entrar'}
          </Button>
        </form>
      </section>
    </main>
  )
}
