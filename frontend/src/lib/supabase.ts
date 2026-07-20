import { createClient } from '@supabase/supabase-js'

/**
 * Garante que falhas de configuração são detetadas no arranque, antes de o utilizador
 * tentar autenticar-se.
 */
function requireEnvironmentVariable(name: string, value: string | undefined): string {
  if (!value?.trim()) {
    throw new Error(`Falta a variável de ambiente requerida: ${name}`)
  }

  return value.trim()
}

const supabaseUrl = requireEnvironmentVariable(
  'VITE_SUPABASE_URL',
  import.meta.env.VITE_SUPABASE_URL
)
const supabasePublishableKey = requireEnvironmentVariable(
  'VITE_SUPABASE_PUBLISHABLE_KEY',
  import.meta.env.VITE_SUPABASE_PUBLISHABLE_KEY
)

/**
 * Cliente único do Supabase no browser.
 *
 * A sessão é persistida pelo SDK e o access token é renovado antes de expirar. Nenhuma
 * credencial privilegiada é entregue ao frontend.
 */
export const supabase = createClient(supabaseUrl, supabasePublishableKey, {
  auth: {
    persistSession: true,
    autoRefreshToken: true,
    detectSessionInUrl: false,
  },
})
