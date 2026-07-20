import '@testing-library/jest-dom/vitest'

// O cliente Supabase valida a configuração no import. Valores locais e não secretos
// mantêm os testes independentes de qualquer projeto real.
vi.stubEnv('VITE_SUPABASE_URL', 'https://test-project.supabase.co')
vi.stubEnv('VITE_SUPABASE_PUBLISHABLE_KEY', 'test-publishable-key')
