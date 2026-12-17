import { DbError } from './errors.js';
import { createDbRequest, parseContentDispositionFileName, type CreateRequestArgs } from './request.js';
import type {
  DbCallOptions, DbDownload, DbDownloadOptions, DbFormat, DbParameters, DbRequest, DbWebApiOptions, StoredProcedureResponse,
} from './types.js';

/**
 * Calls DbWebApi stored procedure endpoints with `fetch`.
 *
 * ```ts
 * const db = new DbWebApiClient({ baseUrl: 'https://server/api/', namingCase: 'CamelCase' });
 * const { ResultSets } = await db.execute<Person>('MyDb.dbo.get_people', { min_id: 3 });
 * ```
 */
export class DbWebApiClient {
  readonly options: Readonly<DbWebApiOptions>;

  constructor(options: DbWebApiOptions = {}) {
    this.options = { ...options };
  }

  /** Runs a stored procedure with a POST; the parameters go in the JSON body. */
  execute<TRow = Record<string, unknown>, TOutput = Record<string, unknown>>(
    sp: string, params?: DbParameters, options?: DbCallOptions,
  ): Promise<StoredProcedureResponse<TRow, TOutput>> {
    return this.send({ method: 'POST', sp, input: params ?? {} }, options);
  }

  /** Runs a stored procedure with a GET; the parameters go in the `JsonInput` query string. Use it for small inputs only. */
  query<TRow = Record<string, unknown>, TOutput = Record<string, unknown>>(
    sp: string, params?: DbParameters, options?: DbCallOptions,
  ): Promise<StoredProcedureResponse<TRow, TOutput>> {
    return this.send({ method: 'GET', sp, input: params }, options);
  }

  /** Runs a stored procedure once per parameter set, in one request. Results come back in the same order. */
  bulkExecute<TRow = Record<string, unknown>, TOutput = Record<string, unknown>>(
    sp: string, paramSets: readonly DbParameters[], options?: DbCallOptions,
  ): Promise<StoredProcedureResponse<TRow, TOutput>[]> {
    return this.send({ method: 'POST', sp, input: paramSets }, options);
  }

  /** Runs a stored procedure and returns the result as a file, such as `csv` or `xlsx`. */
  async download(sp: string, params: DbParameters | undefined, format: DbFormat, options: DbDownloadOptions = {}): Promise<DbDownload> {
    const method = options.method ?? 'POST';
    const response = await this.fetchResponse(
      { method, sp, input: method === 'GET' ? params : (params ?? {}), format, fileName: options.fileName, accept: '*/*' }, options);
    return {
      blob: await response.blob(),
      fileName: parseContentDispositionFileName(response.headers.get('Content-Disposition')),
      contentType: response.headers.get('Content-Type') ?? undefined,
    };
  }

  /** Sends any DbWebApi request and parses the JSON response. The other methods are shortcuts for this one. */
  async send<T>(args: CreateRequestArgs, options?: DbCallOptions): Promise<T> {
    const response = await this.fetchResponse(args, options);
    const text = await response.text();
    if (!text) return undefined as T;
    try {
      return JSON.parse(text) as T;
    } catch (cause) {
      throw new DbError({ status: response.status, statusText: response.statusText, url: response.url, text,
        message: 'The response is not JSON. Ask for another format with download(), or check the URL.', cause });
    }
  }

  /** Describes the request a call would send, without sending it. */
  createRequest(args: CreateRequestArgs, options?: DbCallOptions): DbRequest {
    return createDbRequest(this.options, args, options);
  }

  private async fetchResponse(args: CreateRequestArgs, options: DbCallOptions = {}): Promise<Response> {
    const request = this.createRequest(args, options);
    const fetchFn = this.options.fetch ?? globalThis.fetch;
    if (typeof fetchFn !== 'function') throw new TypeError('No fetch implementation is available; pass one in the options.');

    let response: Response;
    try {
      response = await fetchFn(request.url, {
        method: request.method,
        headers: request.headers,
        body: request.body,
        credentials: request.credentials,
        signal: options.signal,
      });
    } catch (cause) {
      if ((cause as { name?: string })?.name === 'AbortError') throw cause;
      throw new DbError({ status: 0, url: request.url, message: `Could not reach ${request.url}: ${(cause as Error)?.message ?? cause}`, cause });
    }

    if (!response.ok) {
      const text = await response.text().catch(() => '');
      throw DbError.fromResponse(response.status, response.statusText, response.url || request.url, response.headers.get('Content-Type'), text);
    }
    return response;
  }
}
