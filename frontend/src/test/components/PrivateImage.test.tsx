import { render, screen, waitFor } from '@testing-library/react'
import { PrivateImage } from '@/components/chat/PrivateImage'
import { fetchPrivateImage } from '@/services/api'

vi.mock('@/services/api', () => ({
  fetchPrivateImage: vi.fn(),
}))

describe('PrivateImage', () => {
  beforeEach(() => {
    vi.stubGlobal('URL', {
      ...URL,
      createObjectURL: vi.fn(() => 'blob:private-image'),
      revokeObjectURL: vi.fn(),
    })
  })

  afterEach(() => {
    vi.unstubAllGlobals()
  })

  it('should create and revoke the authenticated object URL on unmount', async () => {
    vi.mocked(fetchPrivateImage).mockResolvedValue(new Blob(['image']))
    const view = render(<PrivateImage imageUrl="/api/private-image" />)
    await screen.findByRole('img', { name: 'Imagem anexada à mensagem' })

    view.unmount()

    expect(URL.revokeObjectURL).toHaveBeenCalledWith('blob:private-image')
  })

  it('should show a loading status while the image download is pending', () => {
    vi.mocked(fetchPrivateImage).mockReturnValue(new Promise(() => {}))

    render(<PrivateImage imageUrl="/api/private-image" />)

    expect(screen.getByRole('status')).toHaveTextContent('A carregar imagem...')
  })

  it('should show a safe error message when the download fails', async () => {
    vi.mocked(fetchPrivateImage).mockRejectedValue(new Error('network'))
    render(<PrivateImage imageUrl="/api/private-image" />)

    await waitFor(() =>
      expect(screen.getByRole('alert')).toHaveTextContent('Não foi possível carregar a imagem.')
    )
  })

  it('should request the image with an AbortSignal', () => {
    vi.mocked(fetchPrivateImage).mockReturnValue(new Promise(() => {}))

    render(<PrivateImage imageUrl="/api/private-image" />)

    const [, signal] = vi.mocked(fetchPrivateImage).mock.calls[0]
    expect(signal).toBeInstanceOf(AbortSignal)
  })
})
