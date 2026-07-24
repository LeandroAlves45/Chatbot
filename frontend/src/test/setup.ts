import '@testing-library/jest-dom/vitest'

// O cliente Supabase valida a configuração no import. Valores locais e não secretos
// mantêm os testes independentes de qualquer projeto real.
vi.stubEnv('VITE_SUPABASE_URL', 'https://test-project.supabase.co')
vi.stubEnv('VITE_SUPABASE_PUBLISHABLE_KEY', 'test-publishable-key')

// jsdom não implementa matchMedia. A Sidebar usa-o para fechar o dialog mobile
// quando a janela passa para o layout desktop.
Object.defineProperty(window, 'matchMedia', {
  writable: true,
  value: vi.fn().mockImplementation((query: string) => ({
    matches: false,
    media: query,
    onchange: null,
    addEventListener: vi.fn(),
    removeEventListener: vi.fn(),
    addListener: vi.fn(),
    removeListener: vi.fn(),
    dispatchEvent: vi.fn(),
  })),
})
