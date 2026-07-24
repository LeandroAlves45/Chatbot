import { useEffect, useState } from 'react'
import { fetchPrivateImage } from '@/services/api'

export interface PrivateImageProps {
  imageUrl: string
}

/**
 * Converte uma resposta autenticada num objeto URL temporário.
 */
export function PrivateImage({ imageUrl }: PrivateImageProps) {
  const [objectUrl, setObjectUrl] = useState<string | null>(null)
  const [hasError, setHasError] = useState(false)

  useEffect(() => {
    const controller = new AbortController()
    let currentObjectUrl: string | null = null
    let isActive = true

    void fetchPrivateImage(imageUrl, controller.signal)
      .then((blob) => {
        const nextObjectUrl = URL.createObjectURL(blob)
        if (!isActive) {
          URL.revokeObjectURL(nextObjectUrl)
          return
        }

        currentObjectUrl = nextObjectUrl
        setObjectUrl(nextObjectUrl)
      })
      .catch((error: unknown) => {
        if (isActive && !(error instanceof DOMException && error.name === 'AbortError')) {
          setHasError(true)
        }
      })

    return () => {
      isActive = false
      controller.abort()
      if (currentObjectUrl) {
        URL.revokeObjectURL(currentObjectUrl)
      }
    }
  }, [imageUrl])

  if (hasError) {
    return (
      <span role="alert" className="text-sm text-error">
        Não foi possível carregar a imagem.
      </span>
    )
  }

  if (!objectUrl) {
    return (
      <span role="status" className="text-sm text-text-muted">
        A carregar imagem...
      </span>
    )
  }

  return (
    <img
      src={objectUrl}
      alt="Imagem anexada à mensagem"
      className="max-h-80 max-w-full rounded-[12px] object-contain"
    />
  )
}
