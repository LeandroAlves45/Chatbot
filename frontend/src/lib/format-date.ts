/**
 * Converte data ISO  em tempo relativo curto para sidebar
 * Intl.RelativeTimeFormat: nativo do browser, zero dependências,
 * localizável ('pt-PT' → "há 2 horas").
 */
export function formatRelativeTime(isoDate: string): string {
  const diffMs = Date.now() - new Date(isoDate).getTime();

  // Definição dos valores das unidades em milissegundos
  const minuteMs = 60 * 1000
  const hourMs = 60 * minuteMs
  const dayMs = 24 * hourMs
  const weekMs = 7 * dayMs

  const rtf = new Intl.RelativeTimeFormat('pt-PT', {
    numeric: 'always',
  });

  const absDiffMs = Math.abs(diffMs);

  // Escolhe a unidade maior aplicável: minutos -> horas -> dias -> semanas.
  if (absDiffMs < minuteMs) {
    return 'Agora mesmo';
  }
  if (absDiffMs < hourMs) {
    const minutes = Math.round(absDiffMs / minuteMs);
    return rtf.format(-minutes, 'minute');
  }
  if (absDiffMs < dayMs) {
    const hours = Math.round(absDiffMs / hourMs);
    return rtf.format(-hours, 'hour');
  }
  if (absDiffMs < weekMs) {
    const days = Math.round(absDiffMs / dayMs);
    return rtf.format(-days, 'day');
  }
  const weeks = Math.round(absDiffMs / weekMs);
  return rtf.format(-weeks, 'week');
}

/**
 * Hora curta para timestamps de mensagens (ex: "10:30")
 */
export function formatMessageTime(isoDate: string): string {
  return new Date(isoDate).toLocaleTimeString('pt-PT', {
    hour: '2-digit',
    minute: '2-digit',
  });
}