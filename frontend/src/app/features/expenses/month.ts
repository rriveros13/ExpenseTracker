// Helpers for months written as "yyyy-MM", the format the API uses for its month filter and summary.

const MONTH_PATTERN = /^\d{4}-(0[1-9]|1[0-2])$/;

// Red phase: the supported range is not enforced yet; implemented in the next commit.
export const EARLIEST_MONTH = '';

/** The current month on the user's device. */
export function currentMonth(now: Date = new Date()): string {
  return format(now.getFullYear(), now.getMonth() + 1);
}

/** True for "yyyy-MM" with a month between 01 and 12. */
export function isMonth(value: unknown): value is string {
  return typeof value === 'string' && MONTH_PATTERN.test(value);
}

/** The month `delta` months before (negative) or after (positive) `month`. */
export function addMonths(month: string, delta: number): string {
  const [year, monthNumber] = month.split('-').map(Number);
  // Date normalizes overflowing months (e.g. month 13 becomes January of the next year).
  const shifted = new Date(year, monthNumber - 1 + delta, 1);
  return format(shifted.getFullYear(), shifted.getMonth() + 1);
}

/** Readable name, e.g. "November 2026". */
export function monthLabel(month: string, locale = 'en-US'): string {
  const [year, monthNumber] = month.split('-').map(Number);
  return new Date(year, monthNumber - 1, 1).toLocaleDateString(locale, { month: 'long', year: 'numeric' });
}

function format(year: number, month: number): string {
  return `${year}-${String(month).padStart(2, '0')}`;
}
