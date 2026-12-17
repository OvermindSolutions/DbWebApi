import { beforeEach, describe, expect, it, vi } from 'vitest';
import jQuery from 'jquery';
import { DbError, installDbWebApi, type DbXhrLike } from '../src/index';

const $ = jQuery as unknown as JQueryStatic;

function reply(body: unknown, status = 200) {
  return new Response(typeof body === 'string' ? body : JSON.stringify(body), { status, headers: { 'Content-Type': 'application/json' } });
}

describe('jQuery shim', () => {
  let calls: { url: string; init: RequestInit }[];
  let next: () => Response;

  beforeEach(() => {
    calls = [];
    next = () => reply({ ResultSets: [[{ id: 1 }]], OutputParameters: {}, ReturnValue: 0 });
    installDbWebApi($, {
      fetch: (async (url: string, init: RequestInit) => { calls.push({ url, init }); return next(); }) as unknown as typeof fetch,
    });
  });

  it('postDb sends JSON with credentials and calls the success callback and .done()', async () => {
    const success = vi.fn();
    const result = await new Promise((resolve) => $.postDb('/api/sp', { a: 1 }, success).done(resolve));
    expect(result).toEqual({ ResultSets: [[{ id: 1 }]], OutputParameters: {}, ReturnValue: 0 });
    expect(success).toHaveBeenCalledWith(result, 'success', undefined);
    expect(calls[0]!.url).toBe('/api/sp');
    expect(calls[0]!.init.method).toBe('POST');
    expect(calls[0]!.init.credentials).toBe('include');
    expect(calls[0]!.init.body).toBe('{"a":1}');
  });

  it('postDb passes strings through and sends {} for no input', async () => {
    await $.postDb('sp', '{"raw":true}');
    await $.postDb('sp', null);
    expect(calls.map((c) => c.init.body)).toEqual(['{"raw":true}', '{}']);
  });

  it('postDb with an array bulk-executes', async () => {
    next = () => reply([{ ReturnValue: 1 }, { ReturnValue: 2 }]);
    const data = await $.postDb('sp', [{ a: 1 }, { a: 2 }]);
    expect(calls[0]!.init.body).toBe('[{"a":1},{"a":2}]');
    expect(data).toHaveLength(2);
  });

  it('getDb puts the input in JsonInput', async () => {
    await $.getDb('sp?x=1', { a: 1 });
    await $.getDb('sp');
    expect(calls[0]!.url).toBe('sp?x=1&JsonInput=' + encodeURIComponent('{"a":1}'));
    expect(calls[0]!.init.method).toBe('GET');
    expect(calls[1]!.url).toBe('sp');
  });

  it('calls the error callback with a jqXHR-like object holding the server error', async () => {
    next = () => reply({ Message: 'An error has occurred.', ExceptionMessage: 'Boom' }, 500);
    const failure = vi.fn();
    const [xhr, status, thrown] = await new Promise<[DbXhrLike, string, string]>((resolve) =>
      $.postDb('sp', {}, undefined, failure).fail((...args: unknown[]) => resolve(args as [DbXhrLike, string, string])));
    expect(failure).toHaveBeenCalledOnce();
    expect(status).toBe('error');
    expect(thrown).toBe('Boom');
    expect(xhr.status).toBe(500);
    expect(xhr.responseJSON).toEqual({ Message: 'An error has occurred.', ExceptionMessage: 'Boom' });
    expect(xhr.dbError).toBeInstanceOf(DbError);
  });

  it('rejects an empty bulk array through the error callback, without a request', async () => {
    const failure = vi.fn();
    await new Promise((resolve) => $.postDb('sp', [], undefined, failure).always(resolve));
    expect(failure).toHaveBeenCalledOnce();
    expect(failure.mock.calls[0]![0].dbError).toBeInstanceOf(TypeError);
    expect(calls).toHaveLength(0);
  });

  it('keeps appendJsonToUrl and utcDate from 1.x', () => {
    expect($.appendJsonToUrl('sp', { a: 1 })).toBe('sp?JsonInput=' + encodeURIComponent('{"a":1}'));
    expect($.appendJsonToUrl('sp?x=1', '{"b":2}', 'Input')).toBe('sp?x=1&Input=' + encodeURIComponent('{"b":2}'));
    expect($.appendJsonToUrl('sp', null)).toBe('sp');
    expect($.utcDate(2026, 12, 17).toISOString()).toBe('2026-12-17T00:00:00.000Z');
  });

  it('configure() replaces the client settings', async () => {
    const fetchSpy = vi.fn(async () => reply({}));
    $.dbWebApi.configure({ baseUrl: 'https://srv/api/', namingCase: 'CamelCase', fetch: fetchSpy as unknown as typeof fetch });
    await $.postDb('sp', {});
    expect(fetchSpy).toHaveBeenCalledWith('https://srv/api/sp?NamingCase=CamelCase', expect.anything());
  });

  it('jsonpDb still works through $.ajax but warns once', () => {
    const warn = vi.spyOn(console, 'warn').mockImplementation(() => undefined);
    const ajax = vi.spyOn($, 'ajax').mockImplementation((() => ({})) as never);
    $.jsonpDb('https://srv/sp', { a: 1 });
    $.jsonpDb('https://srv/sp');
    expect(ajax).toHaveBeenCalledWith(expect.objectContaining({ dataType: 'jsonp', url: 'https://srv/sp?JsonInput=' + encodeURIComponent('{"a":1}') }));
    expect(warn).toHaveBeenCalledOnce();
    ajax.mockRestore();
    warn.mockRestore();
  });
});
