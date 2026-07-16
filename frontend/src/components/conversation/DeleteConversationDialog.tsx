/**
 * Modal de confirmação antes de apagar uma conversa
 */
import { Dialog } from '@base-ui/react/dialog'
import { Button } from '@/components/ui/button'

interface DeleteConversationDialogProps {
  isOpen: boolean
  conversationTitle: string
  onConfirm: () => void
  onCancel: () => void
}

export function DeleteConversationDialog({
  isOpen,
  conversationTitle,
  onConfirm,
  onCancel,
}: DeleteConversationDialogProps) {
  return (
    <Dialog.Root
      open={isOpen}
      onOpenChange={(open) => {
        if (!open) onCancel()
      }}
    >
      <Dialog.Portal>
        <Dialog.Backdrop className="fixed inset-0 bg-black/50" />
        <Dialog.Popup className="fixed top-1/2 left-1/2 -translate-x-1/2 -translate-y-1/2 rounded-[14px] border border-white/10 bg-surface p-5 shadow-xl">
          <Dialog.Title>Apagar conversa</Dialog.Title>
          <Dialog.Description>
            Tens a certeza que queres apagar "{conversationTitle}"? Esta ação não pode ser desfeita.
          </Dialog.Description>
          <div className="flex justify-end gap-2">
            <Button variant="ghost" onClick={onCancel}>
              Cancelar
            </Button>
            <Button className="bg-red-600 hover:bg-red-700" onClick={onConfirm}>
              Apagar
            </Button>
          </div>
        </Dialog.Popup>
      </Dialog.Portal>
    </Dialog.Root>
  )
}
