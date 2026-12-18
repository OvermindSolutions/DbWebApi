import { describe, expect, it } from 'vitest';
import { DbError, DbWebApiClient } from '../src/index.js';
import { fakeFetch, json } from './helpers.js';

describe('DbWebApiClient', () => {
  it('POSTs parameters as JSON with credentials, and returns the parsed response', async () => {
    const response = { ResultSets: [[{ id: 1 }]], OutputParameters: { total: 1 }, ReturnValue: 0 };
    const { fetch, calls } = fakeFetch(() => json(response));
    const db = new DbWebApiClient({ baseUrl: 'https://srv/api/', fetch });

    const result = await db.execute<{ id: number }, { total: number }>('MyDb.dbo.get_people', { min_id: 3 });

    expect(result).toEqual(response);
    expect(result.ResultSets[0]![0]!.id).toBe(1);
    expect(calls).toHaveLength(1);
    expect(calls[0]!.url).toBe('https://srv/api/MyDb.dbo.get_people');
    expect(calls[0]!.init.method).toBe('POST');
    expect(calls[0]!.init.credentials).toBe('include');
    expect(calls[0]!.init.body).toBe('{"min_id":3}');
    expect(calls[0]!.init.headers).toMatchObject({ Accept: 'application/json', 'Content-Type': 'application/json; charset=utf-8' });
  });

  it('sends {} when execute() has no parameters', async () => {
    const { fetch, calls } = fakeFetch();
    await new DbWebApiClient({ fetch }).execute('/sp');
    expect(calls[0]!.init.body).toBe('{}');
  });

  it('GETs with parameters in the JsonInput query string and no body', async () => {
    const { fetch, calls } = fakeFetch();
    await new DbWebApiClient({ fetch, baseUrl: '/api' }).query('sp?x=1', { a: 'b&c' });
    expect(calls[0]!.url).toBe('/api/sp?x=1&JsonInput=' + encodeURIComponent('{"a":"b&c"}'));
    expect(calls[0]!.init.method).toBe('GET');
    expect(calls[0]!.init.body).toBeUndefined();
    expect(calls[0]!.init.headers).not.toHaveProperty('Content-Type');
  });

  it('adds NamingCase, extra query values and headers; call options win over client options', async () => {
    const { fetch, calls } = fakeFetch();
    const db = new DbWebApiClient({ fetch, namingCase: 'CamelCase', query: { app: 'x' }, headers: { 'X-A': '1' } });
    await db.execute('sp', {}, { namingCase: 'PascalCase', query: { extra: 2 }, headers: { 'X-B': '2' } });
    expect(calls[0]!.url).toBe('sp?app=x&NamingCase=PascalCase&extra=2');
    expect(calls[0]!.init.headers).toMatchObject({ 'X-A': '1', 'X-B': '2' });
  });

  it('bulkExecute posts an array and rejects empty or non-object input before sending', async () => {
    const { fetch, calls } = fakeFetch(() => json([{ ReturnValue: 1 }, { ReturnValue: 2 }]));
    const db = new DbWebApiClient({ fetch });
    const results = await db.bulkExecute('sp', [{ a: 1 }, { a: 2 }]);
    expect(results.map((r) => r.ReturnValue)).toEqual([1, 2]);
    expect(calls[0]!.init.body).toBe('[{"a":1},{"a":2}]');

    await expect(db.bulkExecute('sp', [])).rejects.toThrow(TypeError);
    await expect(db.bulkExecute('sp', [1 as never])).rejects.toThrow(/plain object/);
    expect(calls).toHaveLength(1);
  });

  it('flattens Oracle associative arrays when asked', async () => {
    const { fetch, calls } = fakeFetch();
    await new DbWebApiClient({ fetch, flattenOracleArrays: true }).execute('sp', { dept: 10, items: [{ id: 1, qty: 2 }, { id: 3, qty: 4 }] });
    expect(JSON.parse(calls[0]!.init.body as string)).toEqual({ dept: 10, id: [1, 3], qty: [2, 4] });
  });

  it('writes dates with the chosen format and leaves Date.prototype.toJSON alone', async () => {
    const original = Date.prototype.toJSON;
    const { fetch, calls } = fakeFetch();
    const when = new Date(Date.UTC(2026, 11, 17, 22, 56, 0, 5));
    await new DbWebApiClient({ fetch, dateFormat: 'utc' }).execute('sp', { when });
    expect(calls[0]!.init.body).toBe('{"when":"2026-12-17T22:56:00.005Z"}');
    expect(Date.prototype.toJSON).toBe(original);
  });

  it('turns a Web API 2 error body into a DbError', async () => {
    const { fetch } = fakeFetch(() => json({
      Message: 'An error has occurred.', ExceptionMessage: 'Procedure not found', ExceptionType: 'SqlException', StackTrace: 'at x',
    }, 500));
    const error = await new DbWebApiClient({ fetch }).execute('https://srv/sp').catch((e: unknown) => e);
    expect(error).toBeInstanceOf(DbError);
    const dbError = error as DbError;
    expect(dbError.status).toBe(500);
    expect(dbError.message).toBe('Procedure not found');
    expect(dbError.exceptionType).toBe('SqlException');
    expect(dbError.stackTrace).toBe('at x');
    expect(dbError.url).toBe('https://srv/sp');
  });

  it('keeps the text of a non-JSON error instead of copying it character by character', async () => {
    const { fetch } = fakeFetch(() => new Response('<html>Bad gateway</html>', { status: 502, statusText: 'Bad Gateway', headers: { 'Content-Type': 'text/html' } }));
    const error = (await new DbWebApiClient({ fetch }).execute('sp').catch((e: unknown) => e)) as DbError;
    expect(error.body).toBeUndefined();
    expect(error.text).toBe('<html>Bad gateway</html>');
    expect(error.message).toBe('HTTP 502 Bad Gateway');
  });

  it('wraps network failures in a DbError with status 0, but lets aborts through', async () => {
    const failing = new DbWebApiClient({ fetch: (async () => { throw new TypeError('Failed to fetch'); }) as typeof fetch });
    const error = (await failing.execute('https://srv/sp').catch((e: unknown) => e)) as DbError;
    expect(error).toBeInstanceOf(DbError);
    expect(error.status).toBe(0);
    expect(error.message).toContain('Failed to fetch');

    const controller = new AbortController();
    const aborting = new DbWebApiClient({
      fetch: ((_u: unknown, init: RequestInit) => new Promise((_r, reject) => init.signal!.addEventListener('abort', () => reject(new DOMException('Aborted', 'AbortError'))))) as typeof fetch,
    });
    const pending = aborting.execute('sp', {}, { signal: controller.signal });
    controller.abort();
    await expect(pending).rejects.toMatchObject({ name: 'AbortError' });
  });

  it('download() asks for the format and file name and returns a Blob with the server file name', async () => {
    const { fetch, calls } = fakeFetch(() => new Response('a,b\r\n1,2\r\n', {
      headers: { 'Content-Type': 'text/csv', 'Content-Disposition': `attachment; filename=people.csv; filename*=UTF-8''people%20%C3%A9.csv` },
    }));
    const file = await new DbWebApiClient({ fetch }).download('sp', { min_id: 1 }, 'csv', { fileName: 'people' });
    expect(calls[0]!.url).toBe('sp?format=csv&FileName=people');
    expect(calls[0]!.init.method).toBe('POST');
    expect(calls[0]!.init.headers).toMatchObject({ Accept: '*/*' });
    expect(file.fileName).toBe('people é.csv');
    expect(file.contentType).toBe('text/csv');
    expect(await file.blob.text()).toBe('a,b\r\n1,2\r\n');
  });

  it('download() with GET sends the parameters in JsonInput', async () => {
    const { fetch, calls } = fakeFetch(() => new Response('x'));
    await new DbWebApiClient({ fetch }).download('sp', { a: 1 }, 'xlsx', { method: 'GET' });
    expect(calls[0]!.url).toBe('sp?format=xlsx&JsonInput=' + encodeURIComponent('{"a":1}'));
  });

  it('reports a non-JSON success body clearly', async () => {
    const { fetch } = fakeFetch(() => new Response('<xml/>', { headers: { 'Content-Type': 'application/xml' } }));
    await expect(new DbWebApiClient({ fetch }).execute('sp')).rejects.toThrow(/not JSON/);
  });
});
