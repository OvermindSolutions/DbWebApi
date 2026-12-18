import type { QueryValues } from './types.js';

const absoluteUrl = /^(?:[a-z][a-z\d+\-.]*:)?\/\//i;

/** True for `https://host/x`, `//host/x` and other scheme-qualified URLs. */
export function isAbsoluteUrl(url: string): boolean {
  return absoluteUrl.test(url);
}

/**
 * Joins a base URL and a stored procedure path with exactly one `/` between them.
 * Absolute paths are returned unchanged; an empty base returns the path.
 */
export function joinUrl(baseUrl: string | undefined, path: string): string {
  if (!baseUrl) return path;
  if (!path) return baseUrl;
  if (isAbsoluteUrl(path)) return path;
  return baseUrl.replace(/\/+$/, '') + '/' + path.replace(/^\/+/, '');
}

/** Appends query string values to a URL that may already have a query string or a `#fragment`. Skips `null` and `undefined`. */
export function appendQuery(url: string, values: QueryValues | undefined): string {
  if (!values) return url;
  const pairs: string[] = [];
  for (const [name, value] of Object.entries(values)) {
    if (value === undefined || value === null) continue;
    pairs.push(encodeURIComponent(name) + '=' + encodeURIComponent(String(value)));
  }
  if (pairs.length === 0) return url;

  const hashAt = url.indexOf('#');
  const hash = hashAt >= 0 ? url.slice(hashAt) : '';
  const head = hashAt >= 0 ? url.slice(0, hashAt) : url;
  const tie = head.includes('?') ? (/[?&]$/.test(head) ? '' : '&') : '?';
  return head + tie + pairs.join('&') + hash;
}
