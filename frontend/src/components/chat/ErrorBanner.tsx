/**
 * Banner de erro: exibe mensagem de erro temporariamente.
 */
export interface ErrorBannerProps {
  message: string;
  onDismiss: () => void;
}

export function ErrorBanner({ message, onDismiss }: ErrorBannerProps) {

  return (
    <div className="mx-auto max-w-[760px] rounded-[10px] border border-red-400/30 bg-red-400/10 px-4 
    py-2 text-[13px] text-red-300">
      {message}
      <button type="button" onClick={onDismiss} aria-label="Fechar erro">
        x
      </button>
    </div>
  );
}