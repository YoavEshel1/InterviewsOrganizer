import { localDateString, parseLocalDate } from './time';

describe('local date functions', () => {
  it('formats the local date without converting it to UTC', () => {
    expect(localDateString(new Date(2026, 0, 9, 23, 45))).toBe('2026-01-09T00:00:00');
  });

  it('parses a date using local calendar values', () => {
    const date = parseLocalDate('2024-02-29T00:00:00');
    expect(date).toEqual(new Date(2024, 1, 29));
    expect(localDateString(date!)).toBe('2024-02-29T00:00:00');
  });

  it('rejects invalid or malformed dates', () => {
    expect(parseLocalDate('2023-02-29')).toBeNull();
    expect(parseLocalDate('not a date')).toBeNull();
  });
});
