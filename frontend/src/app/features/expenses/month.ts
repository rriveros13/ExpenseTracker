// Helpers for months written as "yyyy-MM", the format the API uses for its month filter and summary.

const MONTH_PATTERN = /^\d{4}-(0[1-9]|1[0-2])$/;

// Supported range, the same as the API's. It also keeps years away from 0-99, which JavaScript's Date maps to 1900-1999.
export const EARLIEST_MONTH = '1900-01';
export const LATEST_MONTH = '2999-12';

/** The current month on the user's device. */
export function currentMonth(now: Date = new Date()): string {
  return format(now.getFullYear(), now.getMonth() + 1);
}

/** True for "yyyy-MM" with a month between 01 and 12 inside the supported range. */
export function isMonth(value: unknown): value is string {
  // "yyyy-MM" strings sort chronologically, so the range check is a plain string comparison.
  return typeof value === 'string' && MONTH_PATTERN.test(value) && value >= EARLIEST_MONTH && value <= LATEST_MONTH;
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
