import { addMonths, currentMonth, isMonth, monthLabel } from './month';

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
