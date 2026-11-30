import { addMonths, currentMonth, EARLIEST_MONTH, isMonth, monthLabel } from './month';

describe('month helpers', () => {
  describe('currentMonth', () => {
    it('returns the month of the given date with a leading zero', () => {
      expect(currentMonth(new Date(2026, 2, 15))).toBe('2026-03');
      expect(currentMonth(new Date(2026, 10, 29))).toBe('2026-11');
    });
  });

  describe('isMonth', () => {
    it('accepts yyyy-MM with a real month', () => {
      expect(isMonth('2026-01')).toBe(true);
      expect(isMonth('2026-12')).toBe(true);
    });

    it.each([undefined, null, '', '2026-13', '2026-00', '2026-1', '2026/11', '2026-11-01', 'november'])(
      'rejects %s',
      (value) => {
        expect(isMonth(value)).toBe(false);
      },
    );

    // Same supported range as the API. Also avoids JavaScript's Date mapping years 0-99 to 1900-1999.
    it.each(['0000-01', '0099-12', '1899-12', '3000-01', '9999-12'])('rejects %s, outside 1900-2999', (value) => {
      expect(isMonth(value)).toBe(false);
    });

    it('accepts the edges of the supported range', () => {
      expect(isMonth(EARLIEST_MONTH)).toBe(true);
      expect(isMonth('2999-12')).toBe(true);
      expect(EARLIEST_MONTH).toBe('1900-01');
    });
  });

  describe('addMonths', () => {
    it('moves forward and backward inside a year', () => {
      expect(addMonths('2026-11', -1)).toBe('2026-10');
      expect(addMonths('2026-10', 1)).toBe('2026-11');
    });

    it('crosses year boundaries', () => {
      expect(addMonths('2026-01', -1)).toBe('2025-12');
      expect(addMonths('2026-12', 1)).toBe('2027-01');
      expect(addMonths('2026-11', -13)).toBe('2025-10');
    });
  });

  describe('monthLabel', () => {
    it('spells out the month and year', () => {
      expect(monthLabel('2026-11')).toBe('November 2026');
    });
  });
});
