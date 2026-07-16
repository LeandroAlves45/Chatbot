/**
 * Banner de erro: exibe mensagem de erro temporariamente.
 */
import { XIcon } from 'lucide-react'

export interface ErrorBannerProps {
  message: string
  onDismiss: () => void
}

export function ErrorBanner({ message, onDismiss }: ErrorBannerProps) {
  return (
    <div className="mx-auto flex max-w-190 items-center justify-between gap-3 rounded-[10px] border border-red-400/30 bg-red-400/10 px-4 py-2 text-[13px] text-red-300">
      <span>{message}</span>
      <button
        type="button"
        onClick={onDismiss}
        aria-label="Fechar erro"
        className="shrink-0 rounded-[6px] p-1 hover:bg-red-400/20"
      >
        <XIcon className="size-3.5" />
      </button>
    </div>
  )
}
