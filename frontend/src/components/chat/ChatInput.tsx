/**
 * Caixa de envio: textarea auto-resize + botão de enviar
 * Usado no chat e EmptyState
 */
import { useRef, useState } from 'react'
import { Textarea } from '@/components/ui/textarea'
import { Button } from '@/components/ui/button'
import { ArrowUpIcon, PaperclipIcon, XIcon } from 'lucide-react'
import { useChatStore } from '@/stores/chat-store'
import { toast } from 'sonner'

export interface ChatInputProps {
  // onSend por prop (e não chamar o store diretamente): no chat envia mensagem,
  // no EmptyState cria conversa + envia — o comportamento difere, o visual não.
  onSend: (content: string) => Promise<void>
  isDisabled: boolean
}

export function ChatInput({ onSend, isDisabled }: ChatInputProps) {
  const [content, setContent] = useState('')
  const pendingImage = useChatStore((state) => state.pendingImage)
  const setPendingImage = useChatStore((state) => state.setPendingImage)
  const isUploadingImage = useChatStore((state) => state.isUploadingImage)

  const fileInputRef = useRef<HTMLInputElement>(null)

  function handleInput(e: React.ChangeEvent<HTMLTextAreaElement>) {
    setContent(e.target.value)
    // Auto-resize: encolher e crescer contéudo até 160px (design)
    const el = e.currentTarget
    el.style.height = 'auto'
    el.style.height = `${Math.min(el.scrollHeight, 160)}px`
  }

  async function handleSend() {
    const trimmedContent = content.trim()
    if ((!trimmedContent && !pendingImage) || isDisabled) return
    setContent('')
    try {
      await onSend(trimmedContent)
    } catch {
      setContent(trimmedContent)
      // Distingue "falhou upload" de "falhou streaming", que já tem o
      // seu próprio ErrorBanner
      if (pendingImage) {
        toast.error('Não foi possível enviar a mensagem. Tente novamente.')
      }
    }
  }

  function handleFileSelect(e: React.ChangeEvent<HTMLInputElement>) {
    const file = e.target.files?.[0]
    if (file) {
      setPendingImage(file)
    }
    // Validação de tipo/tamanho no frontend é só feedback rápido ao
    // utilizador — a validação que importa (segurança) é sempre no
    // backend (ImageAttachmentRules), nunca confiar só nisto aqui.
    e.target.value = '' // reset para permitir re-selecionar o mesmo ficheiro
  }

  function handleKeyDown(e: React.KeyboardEvent<HTMLTextAreaElement>): void {
    // Enter envia / Shift+Enter novo parágrafo: convenção natural de chat
    if (e.key === 'Enter' && !e.shiftKey) {
      e.preventDefault()
      handleSend()
    }
  }

  return (
    <div className="shrink-0 px-4 pb-5 pt-3 md:px-7">
      <div className="mx-auto max-w-190">
        {pendingImage && (
          <div className="flex items-center gap-2 px-4 py-1 text-[12px] text-text-muted">
            <span>{pendingImage.name}</span>
            <button type="button" onClick={() => setPendingImage(null)} aria-label="Remover imagem">
              <XIcon className="size-3" />
            </button>
          </div>
        )}
        <div
          className="flex items-end gap-2.5 rounded-[14px] border border-white/10 bg-surface/80 backdrop-blur-md
          py-2.5 pl-3 pr-2.5 transition-[border-color,box-shadow] focus-within:border-brand/40 focus-within:shadow-[0_0_20px_rgba(45,212,191,0.15)] hover:border-brand/40"
        >
          <label className="cursor-pointer">
            <Button
              type="button"
              variant="ghost"
              className="h-11 w-11 shrink-0"
              aria-label="Anexar imagem"
              disabled={isDisabled || isUploadingImage}
              onClick={() => fileInputRef.current?.click()}
            >
              <PaperclipIcon className="size-4" aria-hidden="true" />
            </Button>
            <input
              ref={fileInputRef}
              type="file"
              aria-label="Selecionar imagem"
              accept="image/jpeg,image/png,image/webp,image/gif"
              className="sr-only"
              tabIndex={-1}
              onChange={handleFileSelect}
            />
          </label>

          <Textarea
            rows={1}
            placeholder="Como posso ajudar-te hoje?"
            className="max-h-40 min-h-5.5 flex-1 resize-none bg-transparent py-2
            text-[16px] leading-normal outline-none placeholder:text-text-muted md:text-[14.5px]"
            value={content}
            onChange={(e) => handleInput(e)}
            onKeyDown={handleKeyDown}
            disabled={isDisabled}
          />
          <Button
            type="button"
            disabled={isDisabled || isUploadingImage || (!content.trim() && !pendingImage)}
            className="h-9 w-9 shrink-0 rounded-[10px] bg-linear-to-r from-brand to-brand-secondary shadow-[0_0_0_rgba(45,212,191,0)] transition-shadow hover:shadow-[0_0_16px_rgba(45,212,191,0.4)]"
            onClick={handleSend}
            aria-label="Enviar mensagem"
          >
            <ArrowUpIcon />
          </Button>
        </div>
        <p className="mt-2 text-center text-[11px] text-text-muted">
          Claude é uma IA e pode cometer erros. Por favor, verifique as respostas.
        </p>
      </div>
    </div>
  )
}
