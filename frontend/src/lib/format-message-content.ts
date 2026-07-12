/**
 * Formata conteúdo de mensagens do assistente para exibição plain-text.
 * Markdown completo fica para sprint futuro — por agora remove sintaxe
 * que aparece literalmente na UI (ex.: "# Olá" em vez de "Olá").
 */
export function formatAssistantContent(content: string): string {
  return content
    .split('\n')
    .map(line => line.replace(/^#{1,6}\s+/, ''))
    .join('\n');
}
