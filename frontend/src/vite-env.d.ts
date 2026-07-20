/// <reference types="vite/client" />

interface ImportMetaEnv {
  /** URL base da API ASP.NET Core. */
  readonly VITE_API_URL: string

  /** URL pública do projeto Supabase */
  readonly VITE_SUPABASE_URL: string

  /** Chave pública do projeto Supabase */
  readonly VITE_SUPABASE_PUBLISHABLE_KEY: string
}

interface ImportMeta {
  readonly env: ImportMetaEnv
}
