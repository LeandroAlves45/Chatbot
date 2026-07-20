import { render, screen } from '@testing-library/react'
import userEvent from '@testing-library/user-event'

import { LoginPage } from '@/components/auth/LoginPage'
import { useAuthStore } from '@/stores/auth-store'

beforeEach(() => {
  useAuthStore.setState({
    session: null,
    isInitializing: false,
    isSigningIn: false,
    error: null,
    signIn: vi.fn().mockResolvedValue(true),
  })
})

describe('LoginPage', () => {
  it('should submits the entered credentials', async () => {
    const user = userEvent.setup()
    const signIn = vi.fn().mockResolvedValue(true)
    useAuthStore.setState({ signIn })
    render(<LoginPage />)

    await user.type(screen.getByLabelText('Email'), 'user@example.com')
    await user.type(screen.getByLabelText('Palavra-passe'), 'password123')
    await user.click(screen.getByRole('button', { name: 'Entrar' }))

    expect(signIn).toHaveBeenCalledWith('user@example.com', 'password123')
  })

  it('should presents authentication errors as an acessible alert', async () => {
    useAuthStore.setState({
      error: 'O email ou a palavra-passe estão incorretos.',
    })

    render(<LoginPage />)

    expect(screen.getByRole('alert')).toHaveTextContent(
      'O email ou a palavra-passe estão incorretos.'
    )
  })

  it('should disables submission while authentication is pending', async () => {
    useAuthStore.setState({
      isSigningIn: true,
    })

    render(<LoginPage />)

    expect(screen.getByRole('button', { name: 'A entrar...' })).toBeDisabled()
  })
})
