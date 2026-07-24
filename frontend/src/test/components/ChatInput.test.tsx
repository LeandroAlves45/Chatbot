/**
 * Testes do ChatInput — componente puro via props.
 * onSend é vi.fn(): fronteira do contrato público, não mock de sistema.
 */

import { render, screen, waitFor } from '@testing-library/react'
import userEvent from '@testing-library/user-event'
import { ChatInput } from '@/components/chat/ChatInput'
import { useChatStore } from '@/stores/chat-store'

/**
 * Helper para renderizar o componente com os props fornecidos.
 */
interface RenderChatInputOptions {
  onSend?: (content: string) => Promise<void>
  isDisabled?: boolean
}

function renderChatInput(options?: RenderChatInputOptions) {
  const onSend = options?.onSend ?? vi.fn().mockResolvedValue(undefined)
  const isDisabled = options?.isDisabled ?? false

  render(<ChatInput onSend={onSend} isDisabled={isDisabled} />)

  return {
    onSend,
    textarea: screen.getByPlaceholderText('Como posso ajudar-te hoje?'),
    sendButton: screen.getByRole('button', { name: 'Enviar mensagem' }),
  }
}

interface Deferred<T> {
  promise: Promise<T>
  resolve: (value: T) => void
  reject: (reason?: unknown) => void
}

function deferredPromise<T>(): Deferred<T> {
  let resolve!: (value: T) => void
  let reject!: (reason?: unknown) => void

  const promise = new Promise<T>((res, rej) => {
    resolve = res
    reject = rej
  })
  return { promise, resolve, reject }
}

async function typeAndSend(textarea: HTMLElement, content: string) {
  const user = userEvent.setup()
  await user.type(textarea, content)
  await user.keyboard('{Enter}')
}

describe('ChatInput', () => {
  it('should call onSend with trimmed content when Enter is pressed', async () => {
    const onSend = vi.fn().mockResolvedValue(undefined)
    const { textarea } = renderChatInput({ onSend })

    await typeAndSend(textarea, ' Olá ')

    expect(onSend).toHaveBeenCalledOnce()
    expect(onSend).toHaveBeenCalledWith('Olá')
  })

  it('should call onSend when send button is clicked', async () => {
    const user = userEvent.setup()
    const onSend = vi.fn().mockResolvedValue(undefined)
    const { textarea, sendButton } = renderChatInput({ onSend })

    await user.type(textarea, ' Olá ')
    await user.click(sendButton)

    await waitFor(() => {
      expect(onSend).toHaveBeenCalledWith('Olá')
    })
  })

  it('should insert a newline instead of sending on Shift + Enter', async () => {
    const user = userEvent.setup()
    const onSend = vi.fn()
    const { textarea } = renderChatInput({ onSend })

    await user.type(textarea, ' linha 1 ')
    await user.keyboard('{Shift>}{Enter}{/Shift}')
    await user.type(textarea, ' linha 2 ')

    expect(onSend).not.toHaveBeenCalled()
    expect(textarea).toHaveValue(' linha 1 \n linha 2 ')
  })

  it('should not send empty messages on Enter', async () => {
    const user = userEvent.setup()
    const onSend = vi.fn()
    const { textarea } = renderChatInput({ onSend })

    await user.type(textarea, '   ')
    await user.keyboard('{Enter}')

    expect(onSend).not.toHaveBeenCalled()
  })

  it('should not send when textarea is empty and Enter is pressed', async () => {
    const user = userEvent.setup()
    const onSend = vi.fn()
    const { textarea } = renderChatInput({ onSend })

    await user.click(textarea)
    await user.keyboard('{Enter}')

    expect(onSend).not.toHaveBeenCalled()
  })

  it('should disable send button when content is only whitespace', async () => {
    const user = userEvent.setup()
    const { textarea, sendButton } = renderChatInput({ isDisabled: false })

    await user.type(textarea, '   ')

    expect(sendButton).toBeDisabled()
  })

  it('should clear textarea after a successful send', async () => {
    const { textarea } = renderChatInput({
      onSend: vi.fn().mockResolvedValue(undefined),
    })

    await typeAndSend(textarea, ' Olá ')

    expect(textarea).toHaveValue('')
  })

  it('should restore the text when onSend rejects', async () => {
    const onSend = vi.fn().mockRejectedValue(new Error('Falhou'))
    const { textarea } = renderChatInput({ onSend })

    await typeAndSend(textarea, ' Olá ')

    await waitFor(() => {
      expect(textarea).toHaveValue('Olá')
    })
  })

  it('should clear textarea optimistically even when onSend is slow', async () => {
    const { promise } = deferredPromise<void>()
    const onSend = vi.fn().mockReturnValue(promise)
    const { textarea } = renderChatInput({ onSend })

    await typeAndSend(textarea, ' Olá ')

    expect(textarea).toHaveValue('')
  })

  it('should disable the send button while disabled prop is true', () => {
    const { sendButton } = renderChatInput({ isDisabled: true })

    expect(sendButton).toBeDisabled()
  })

  it('should disable the textarea while disabled prop is true', async () => {
    const { textarea } = renderChatInput({ isDisabled: true })

    expect(textarea).toBeDisabled()
  })

  it('should not call onSend when disabled and Enter is pressed', async () => {
    const user = userEvent.setup()
    const onSend = vi.fn()
    const { textarea } = renderChatInput({ onSend, isDisabled: true })

    await user.type(textarea, ' Olá ')
    await user.keyboard('{Enter}')

    expect(onSend).not.toHaveBeenCalled()
  })

  it('should render disclaimer text', () => {
    renderChatInput()

    expect(screen.getByText(/Claude é uma IA/)).toBeInTheDocument()
  })

  it('should render send button with accessible label', async () => {
    renderChatInput()

    expect(screen.getByRole('button', { name: 'Enviar mensagem' })).toBeInTheDocument()
  })
})

describe('ChatInput -> image attachment', () => {
  const initialState = useChatStore.getState()
  beforeEach(() => {
    useChatStore.setState(initialState, true)
  })

  it('should call setPendingImage with the selected file', async () => {
    const user = userEvent.setup()
    renderChatInput()
    const file = new File(['content'], 'foto.png', { type: 'image/png' })
    const fileInput = document.querySelector('input[type="file"]') as HTMLInputElement

    await user.upload(fileInput, file)

    expect(useChatStore.getState().pendingImage).toEqual(file)
  })

  it('should show the pending image file name', async () => {
    const user = userEvent.setup()
    renderChatInput()
    const file = new File(['content'], 'foto.png', { type: 'image/png' })
    const fileInput = document.querySelector('input[type="file"]') as HTMLInputElement

    await user.upload(fileInput, file)

    expect(await screen.findByText('foto.png')).toBeInTheDocument()
  })

  it('should clear the pending image when the remove button is clicked', async () => {
    const user = userEvent.setup()
    useChatStore.setState({
      pendingImage: new File(['x'], 'foto.png', { type: 'image/png' }),
    })
    renderChatInput()

    await user.click(screen.getByLabelText('Remover imagem'))

    expect(useChatStore.getState().pendingImage).toBeNull()
  })

  it('should disable the send button while isUploadingImage is true', async () => {
    useChatStore.setState({
      isUploadingImage: true,
    })

    renderChatInput()

    expect(screen.getByRole('button', { name: 'Enviar mensagem' })).toBeDisabled()
  })

  it('should enable the send button when only a pending image is present', async () => {
    useChatStore.setState({
      pendingImage: new File(['x'], 'foto.png', { type: 'image/png' }),
    })

    renderChatInput()

    expect(screen.getByRole('button', { name: 'Enviar mensagem' })).toBeEnabled()
  })

  it('should open the file picker through a keyboard-focusable button', async () => {
    const user = userEvent.setup()
    renderChatInput()

    await user.tab()

    expect(screen.getByRole('button', { name: 'Anexar imagem' })).toHaveFocus()
  })

  it('should send only an image with empty content', async () => {
    const user = userEvent.setup()
    const onSend = vi.fn().mockResolvedValue(undefined)
    useChatStore.setState({
      pendingImage: new File(['x'], 'foto.png', { type: 'image/png' }),
    })
    renderChatInput({ onSend })

    await user.click(screen.getByRole('button', { name: 'Enviar mensagem' }))

    expect(onSend).toHaveBeenCalledWith('')
  })
})
