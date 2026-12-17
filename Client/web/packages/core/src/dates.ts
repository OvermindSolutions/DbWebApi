import type { DateFormat } from './types.js';

const pad = (n: number, width = 2) => String(Math.abs(n)).padStart(width, '0');

function localIso(date: Date): string {
  return `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}` +
    `T${pad(date.getHours())}:${pad(date.getMinutes())}:${pad(date.getSeconds())}.${pad(date.getMilliseconds(), 3)}`;
}

/** Writes a `Date` in one of the {@link DateFormat} styles. */
export function formatDate(date: Date, format: DateFormat = 'offset'): string {
  switch (format) {
    case 'utc':
      return date.toISOString();
    case 'local':
      return localIso(date);
    case 'offset': {
      const offset = -date.getTimezoneOffset();
      const sign = offset >= 0 ? '+' : '-';
      return localIso(date) + sign + pad(Math.trunc(Math.abs(offset) / 60)) + ':' + pad(Math.abs(offset) % 60);
    }
    default:
      throw new RangeError(`Unknown date format: ${String(format)}`);
  }
}

/**
 * A `JSON.stringify` replacer that writes dates in the chosen style.
 * Nothing global is changed: `Date.prototype.toJSON` stays as it is.
 */
export function createDateReplacer(format: DateFormat = 'offset'): (this: unknown, key: string, value: unknown) => unknown {
  return function (this: unknown, key: string, value: unknown): unknown {
    // JSON.stringify calls Date.prototype.toJSON before the replacer, so look at the original value on the holder.
    const original = (this as Record<string, unknown> | null)?.[key];
    return original instanceof Date ? formatDate(original, format) : value;
  };
}

/** `JSON.stringify` with dates written in the chosen style. */
export function toJson(value: unknown, format: DateFormat = 'offset'): string {
  return JSON.stringify(value, createDateReplacer(format));
}

/**
 * Builds a `Date` from UTC parts; `month` is 1-12. With no arguments it returns today at 00:00 UTC.
 * Pass a `Date` to get the same wall-clock time read as UTC.
 */
export function utcDate(year?: number | Date, month = 1, day = 1, hour = 0, minute = 0, second = 0, millisecond = 0): Date {
  if (year instanceof Date) {
    return new Date(Date.UTC(year.getFullYear(), year.getMonth(), year.getDate(),
      year.getHours(), year.getMinutes(), year.getSeconds(), year.getMilliseconds()));
  }
  if (year === undefined) {
    const now = new Date();
    return new Date(Date.UTC(now.getFullYear(), now.getMonth(), now.getDate()));
  }
  const date = new Date(Date.UTC(2000, month - 1, day, hour, minute, second, millisecond));
  date.setUTCFullYear(year); // Date.UTC maps years 0-99 to 1900-1999
  return date;
}
