import { toJson } from './dates.js';
import { flattenOracleParams } from './oracle.js';
import { appendQuery, joinUrl } from './url.js';
import type { DbCallOptions, DbHttpMethod, DbInput, DbParameters, DbRequest, DbWebApiOptions, QueryValues } from './types.js';

/** Query string names the server reads. They match `DbWebApiOptions.QueryStringContract` on the server. */
export const QueryNames = {
  format: 'format',
  namingCase: 'NamingCase',
  fileName: 'FileName',
  jsonInput: 'JsonInput',
} as const;

const isPlainObject = (value: unknown): value is DbParameters =>
  typeof value === 'object' && value !== null && !Array.isArray(value) && !(value instanceof Date);

/** Checks the input the same way the 1.x clients did, and turns it into JSON text. */
export function serializeInput(input: DbInput | undefined, options: Pick<DbWebApiOptions, 'dateFormat' | 'flattenOracleArrays'> = {}): string {
  if (input === undefined || input === null) return '{}';
  if (typeof input === 'string') return input;
  if (Array.isArray(input)) {
    if (input.length === 0) throw new TypeError('Bulk execution needs at least one parameter set.');
    if (!input.every(isPlainObject)) throw new TypeError('Each parameter set of a bulk execution must be a plain object.');
    const sets = options.flattenOracleArrays ? input.map((set) => flattenOracleParams(set)) : input;
    return toJson(sets, options.dateFormat);
  }
  if (!isPlainObject(input)) throw new TypeError('Input parameters must be a plain object, an array of plain objects or a JSON string.');
  return toJson(options.flattenOracleArrays ? flattenOracleParams(input) : input, options.dateFormat);
}

/** Adds `JsonInput=<json>` to a URL, as the server expects for parameters sent with GET. */
export function appendJsonInput(url: string, input: DbInput | undefined, options: Pick<DbWebApiOptions, 'dateFormat' | 'flattenOracleArrays'> = {}): string {
  if (input === undefined || input === null || input === '') return url;
  return appendQuery(url, { [QueryNames.jsonInput]: serializeInput(input, options) });
}

export interface CreateRequestArgs {
  method: DbHttpMethod;
  /** Stored procedure path, relative to `baseUrl` or absolute, e.g. `MyDb.dbo.get_people`. */
  sp: string;
  input?: DbInput;
  /** `body` (default for everything but GET) or `query` (the `JsonInput` query string). */
  inputIn?: 'body' | 'query';
  /** Response format, sent as the `format` query string. */
  format?: string;
  fileName?: string;
  accept?: string;
}

/** Describes a DbWebApi request without sending it. The fetch client and the framework wrappers all use this. */
export function createDbRequest(client: DbWebApiOptions, args: CreateRequestArgs, call: DbCallOptions = {}): DbRequest {
  if (!args.sp) throw new TypeError('A stored procedure URL is required.');
  const serialize = {
    dateFormat: call.dateFormat ?? client.dateFormat,
    flattenOracleArrays: call.flattenOracleArrays ?? client.flattenOracleArrays,
  };
  const namingCase = call.namingCase ?? client.namingCase;
  const query: QueryValues = {
    ...client.query,
    [QueryNames.namingCase]: namingCase,
    [QueryNames.format]: args.format,
    [QueryNames.fileName]: args.fileName,
    ...call.query,
  };

  let url = appendQuery(joinUrl(client.baseUrl, args.sp), query);
  const inputIn = args.inputIn ?? (args.method === 'GET' ? 'query' : 'body');
  let body: string | undefined;
  if (inputIn === 'query') url = appendJsonInput(url, args.input, serialize);
  else body = serializeInput(args.input, serialize);

  const headers: Record<string, string> = { Accept: args.accept ?? 'application/json', ...client.headers, ...call.headers };
  if (body !== undefined) headers['Content-Type'] = 'application/json; charset=utf-8';

  return { method: args.method, url, headers, body, credentials: client.credentials ?? 'include' };
}

/** Reads the file name from a `Content-Disposition` header, preferring the RFC 5987 `filename*` form. */
export function parseContentDispositionFileName(header: string | null | undefined): string | undefined {
  if (!header) return undefined;
  const star = /filename\*\s*=\s*([^']*)'[^']*'([^;]+)/i.exec(header);
  if (star) {
    try {
      return decodeURIComponent(star[2]!.trim().replace(/^"|"$/g, ''));
    } catch {
      // Fall back to the plain parameter.
    }
  }
  const plain = /filename\s*=\s*("((?:\\.|[^"\\])*)"|[^;]+)/i.exec(header);
  if (!plain) return undefined;
  return plain[2] !== undefined ? plain[2].replace(/\\(.)/g, '$1') : plain[1]!.trim();
}
