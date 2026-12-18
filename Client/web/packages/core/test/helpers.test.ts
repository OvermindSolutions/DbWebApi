import { afterEach, describe, expect, it, vi } from 'vitest';
import {
  appendQuery, createDateReplacer, flattenOracleParams, formatDate, joinUrl, parseContentDispositionFileName, serializeInput, utcDate,
} from '../src/index.js';

describe('joinUrl', () => {
  it.each([
    ['https://srv/api/', '/sp', 'https://srv/api/sp'],
    ['https://srv/api', 'sp', 'https://srv/api/sp'],
    ['https://srv/api//', '//other/sp', '//other/sp'],
    ['https://srv/api', 'http://other/sp', 'http://other/sp'],
    ['', 'sp', 'sp'],
    [undefined, '/sp', '/sp'],
    ['https://srv/api', '', 'https://srv/api'],
  ])('joinUrl(%s, %s) = %s', (base, path, expected) => {
    expect(joinUrl(base, path)).toBe(expected);
  });
});

describe('appendQuery', () => {
  it('adds values with the right separator and keeps the fragment', () => {
    expect(appendQuery('sp', { a: 1, b: undefined, c: null, d: 'x y' })).toBe('sp?a=1&d=x%20y');
    expect(appendQuery('sp?z=0', { a: true })).toBe('sp?z=0&a=true');
    expect(appendQuery('sp?', { a: 1 })).toBe('sp?a=1');
    expect(appendQuery('sp#top', { a: 1 })).toBe('sp?a=1#top');
    expect(appendQuery('sp', {})).toBe('sp');
  });
});

describe('dates', () => {
  afterEach(() => { vi.unstubAllEnvs(); });

  const date = new Date(2026, 11, 18, 0, 56, 7, 89); // local time

  it('formats local time with and without offset', () => {
    expect(formatDate(date, 'local')).toBe('2026-12-18T00:56:07.089');
    const offset = -date.getTimezoneOffset();
    const sign = offset >= 0 ? '+' : '-';
    const hh = String(Math.trunc(Math.abs(offset) / 60)).padStart(2, '0');
    const mm = String(Math.abs(offset) % 60).padStart(2, '0');
    expect(formatDate(date, 'offset')).toBe(`2026-12-18T00:56:07.089${sign}${hh}:${mm}`);
    expect(formatDate(date, 'utc')).toBe(date.toISOString());
  });

  it('replaces nested dates only', () => {
    const text = JSON.stringify({ a: date, b: [date], c: '2026', d: { e: date } }, createDateReplacer('local'));
    expect(JSON.parse(text)).toEqual({ a: '2026-12-18T00:56:07.089', b: ['2026-12-18T00:56:07.089'], c: '2026', d: { e: '2026-12-18T00:56:07.089' } });
  });

  it('utcDate builds UTC dates like the 1.x helper', () => {
    expect(utcDate(2026, 12, 17, 22, 56).toISOString()).toBe('2026-12-17T22:56:00.000Z');
    expect(utcDate(2026).toISOString()).toBe('2026-01-01T00:00:00.000Z');
    expect(utcDate(date).toISOString()).toBe('2026-12-18T00:56:07.089Z');
    expect(utcDate(50, 1, 1).getUTCFullYear()).toBe(50);
    const today = utcDate();
    expect(today.getUTCHours()).toBe(0);
    expect(today.getUTCDate()).toBe(new Date().getDate());
  });
});

describe('flattenOracleParams', () => {
  it('divides arrays of objects into one array per property', () => {
    expect(flattenOracleParams({ dept: 10, items: [{ id: 1, qty: 2 }, { id: 3 }] })).toEqual({ dept: 10, id: [1, 3], qty: [2, undefined] });
    expect(flattenOracleParams([{ a: 1 }, { a: 2 }])).toEqual({ a: [1, 2] });
  });

  it('leaves scalar arrays, empty arrays and dates alone, and lets scalars win name clashes', () => {
    const when = new Date();
    expect(flattenOracleParams({ ids: [1, 2], none: [], when, rows: [{ id: 9 }], id: 'kept' }))
      .toEqual({ ids: [1, 2], none: [], when, id: 'kept' });
  });
});

describe('serializeInput', () => {
  it('passes strings through and refuses other non-object input', () => {
    expect(serializeInput('{"raw":1}')).toBe('{"raw":1}');
    expect(serializeInput(undefined)).toBe('{}');
    expect(() => serializeInput(5 as never)).toThrow(TypeError);
    expect(() => serializeInput(new Date() as never)).toThrow(TypeError);
  });
});

describe('parseContentDispositionFileName', () => {
  it.each([
    ['attachment; filename=people.csv', 'people.csv'],
    ['attachment; filename="my \\"file\\".csv"', 'my "file".csv'],
    [`attachment; filename="a.csv"; filename*=UTF-8''%E2%82%AC.csv`, '€.csv'],
    ['inline', undefined],
    [null, undefined],
  ])('%s -> %s', (header, expected) => {
    expect(parseContentDispositionFileName(header)).toBe(expected);
  });
});
