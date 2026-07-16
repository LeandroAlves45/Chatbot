/**
 * Marca da aplicação: quadrado em gradiente brand com um cursor de
 * streaming recortado a transparente (referência ao "Claude a escrever...").
 * SVG inline em vez de raster: mesmo ficheiro, nítido em qualquer tamanho.
 */
import { useId } from 'react'

export interface LogoProps {
  size?: number
  className?: string
  /** Nome acessível. "Claude" nos avatares repetidos por mensagem evita
   * verbosidade no leitor de ecrã; o nome completo fica para usos únicos
   * (Sidebar, EmptyState). */
  label?: string
}

export function Logo({ size = 40, className, label = 'Claude Personal Assistant' }: LogoProps) {
  const id = useId()

  return (
    <svg
      width={size}
      height={size}
      viewBox="0 0 100 100"
      className={className}
      role="img"
      aria-label={label}
    >
      <defs>
        <linearGradient id={`${id}-grad`} x1="0%" y1="0%" x2="100%" y2="100%">
          <stop offset="0%" stopColor="#2dd4bf" />
          <stop offset="100%" stopColor="#a8e063" />
        </linearGradient>
        {/* Barra recortada a transparente (não pintada na cor de fundo) ->
            mantém-se correta em qualquer superfície onde o Logo for colocado. */}
        <mask id={`${id}-mask`}>
          <rect width="100" height="100" fill="#fff" />
          <rect x="66" y="24" width="12" height="52" rx="6" fill="#000" />
        </mask>
      </defs>
      <rect width="100" height="100" rx="26" fill={`url(#${id}-grad)`} mask={`url(#${id}-mask)`} />
    </svg>
  )
}
