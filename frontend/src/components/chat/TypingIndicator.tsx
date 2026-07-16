/**
 * Indicador "Claude está a escrever..." mostrado enquanto isSending.
 */
import { Logo } from '@/components/Logo'

export function TypingIndicator() {
  return (
    <div className="flex items-start gap-3">
      <Logo size={28} className="mt-0.5 shrink-0" label="Claude" />
      <span className="inline-flex items-center gap-1.5 text-[11.5px] text-brand-secondary">
        <span className="h-1.5 w-1.5 animate-pulse rounded-full bg-brand-secondary" />
        Claude está a escrever...
      </span>
    </div>
  )
}
