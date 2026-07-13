/**
 * Testes para a função formatDate.
 */
import { formatRelativeTime, formatMessageTime } from '@/lib/format-date';

describe('formatRelativeTime', () => {
  beforeEach(() => {
    vi.setSystemTime(new Date('2026-07-11T15:00:00Z'));
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  it('should returns "Agora mesmo" for dates under one minute old', () => {
    const result = formatRelativeTime('2026-07-11T14:59:30Z');

    expect(result).toBe('Agora mesmo');
  });

  it('should returns "há x hora" for a date earlier today', () => {
    const result = formatRelativeTime('2026-07-11T14:00:00Z');

    expect(result).toContain('hora');
  });

  it('should returns "há x dias" for a date within a week', () => {
    const result = formatRelativeTime('2026-07-10T15:00:00Z');

    expect(result).toContain('dia');
  });
});

describe('formatMessageTime', () => {
  it('should formats time as two-digit hours and minutes', () => {
    const result = formatMessageTime('2026-07-11T14:59:00');

    expect(result).toBe('14:59');
  });
});