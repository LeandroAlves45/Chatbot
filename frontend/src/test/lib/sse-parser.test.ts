/**
 * Testes do parser SSE: framing compatível com LF, CRLF e delimitadores
 * divididos entre chunks de rede. Cada teste valida um comportamento
 * observável de extractSseEvents, não o loop interno.
 */

import { extractSseEvents } from '@/lib/sse-parser'

describe('extractSseEvents', () => {
  it('should extract an event delimited by LF', () => {
    const { events, remainder } = extractSseEvents('event: chunk\ndata: {"text":"Olá"}\n\n')

    expect(events).toEqual([{ event: 'chunk', data: '{"text":"Olá"}' }])
    expect(remainder).toBe('')
  })

  it('should extract an event delimited by CRLF', () => {
    const { events, remainder } = extractSseEvents('event: done\r\ndata: {"ok":true}\r\n\r\n')

    expect(events).toEqual([{ event: 'done', data: '{"ok":true}' }])
    expect(remainder).toBe('')
  })

  it('should join multiple data lines with a newline', () => {
    const { events } = extractSseEvents('event: chunk\ndata: linha1\ndata: linha2\n\n')

    expect(events).toEqual([{ event: 'chunk', data: 'linha1\nlinha2' }])
  })

  it('should ignore comment lines starting with a colon', () => {
    const { events } = extractSseEvents(':keep-alive\nevent: chunk\ndata: valor\n\n')

    expect(events).toEqual([{ event: 'chunk', data: 'valor' }])
  })

  it('should return an incomplete event in the remainder without processing it', () => {
    const { events, remainder } = extractSseEvents('event: chunk\ndata: incomp')

    expect(events).toEqual([])
    expect(remainder).toBe('event: chunk\ndata: incomp')
  })

  it('should preserve a CRLF sequence split across two network chunks', () => {
    const first = extractSseEvents('event: chunk\r\ndata: valor\r\n')
    expect(first.events).toEqual([])

    const second = extractSseEvents(`${first.remainder}\r\n`)
    expect(second.events).toEqual([{ event: 'chunk', data: 'valor' }])
    expect(second.remainder).toBe('')
  })
})
