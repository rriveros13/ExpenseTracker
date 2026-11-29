// Helpers for months written as "yyyy-MM", the format the API uses for its month filter and summary.

// Red phase stubs: implemented in the next commit.
const notImplemented = (): never => {
  throw new Error('Not implemented');
};

/** The current month on the user's device. */
export function currentMonth(_now: Date = new Date()): string {
  return notImplemented();
}

/** True for "yyyy-MM" with a month between 01 and 12. */
export function isMonth(_value: unknown): _value is string {
  return notImplemented();
}

/** The month `delta` months before (negative) or after (positive) `month`. */
export function addMonths(_month: string, _delta: number): string {
  return notImplemented();
}

/** Readable name, e.g. "November 2026". */
export function monthLabel(_month: string, _locale = 'en-US'): string {
  return notImplemented();
}
