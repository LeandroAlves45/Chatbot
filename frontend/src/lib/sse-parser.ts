/**
 * Bloco SSE já separado do stream
 */
export interface ParsedSseEvent {
  event: string
  data: string
}

const EVENT_SEPARATOR = /\r\n\r\n|\n\n|\r\r/
const LINE_SEPARATOR = /\r\n|\n|\r/

/**
 * Extrai todos os eventos completos e preserva e preserva o fragmento final.
 * A regex opera sobre o buffer inteiro para suportar CRLF dividido entre chunks.
 */
export function extractSseEvents(buffer: string): {
  events: ParsedSseEvent[]
  remainder: string
} {
  const events: ParsedSseEvent[] = []
  let remainder = buffer

  while (true) {
    const separator = EVENT_SEPARATOR.exec(remainder)
    if (!separator || separator.index === undefined) {
      break
    }

    const block = remainder.slice(0, separator.index)
    remainder = remainder.slice(separator.index + separator[0].length)
    events.push(parseSseBlock(block))
  }

  return { events, remainder }
}

/**
 * Processa campos event e data segundo o framing SSE.
 * Múltiplas linhas data são concatenadas com newline.
 */
export function parseSseBlock(block: string): ParsedSseEvent {
  let event = 'message'
  const dataLines: string[] = []

  for (const line of block.split(LINE_SEPARATOR)) {
    if (line.startsWith(':')) {
      continue
    }

    const separatorIndex = line.indexOf(':')
    const field = separatorIndex === -1 ? line : line.slice(0, separatorIndex)
    let value = separatorIndex === -1 ? '' : line.slice(separatorIndex + 1)

    if (value.startsWith(' ')) {
      value = value.slice(1)
    }

    if (field === 'event') {
      event = value
    } else if (field === 'data') {
      dataLines.push(value)
    }
  }

  return { event, data: dataLines.join('\n') }
}
