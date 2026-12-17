import { vi } from 'vitest';

export interface Captured { url: string; init: RequestInit }

/** A fetch stand-in that records each call and answers with the given response. */
export function fakeFetch(respond: (call: Captured) => Response | Promise<Response> = () => json({ ResultSets: [], OutputParameters: {}, ReturnValue: null })) {
  const calls: Captured[] = [];
  const fn = vi.fn(async (url: RequestInfo | URL, init?: RequestInit) => {
    const call = { url: String(url), init: init ?? {} };
    calls.push(call);
    return respond(call);
  });
  return { fetch: fn as unknown as typeof fetch, calls };
}

export function json(body: unknown, status = 200, headers: Record<string, string> = {}): Response {
  return new Response(JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json; charset=utf-8', ...headers } });
}
