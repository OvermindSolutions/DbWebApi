/**
 * Input parameters of one stored procedure call, keyed by parameter name (without the `@` or `:` prefix).
 */
export type DbParameters = Record<string, unknown>;

/** Anything the client can send as a request body: one parameter set, several (bulk), or JSON text you built yourself. */
export type DbInput = DbParameters | readonly DbParameters[] | string;

/** The JSON a DbWebApi endpoint returns for one stored procedure call. */
export interface StoredProcedureResponse<TRow = Record<string, unknown>, TOutput = Record<string, unknown>> {
  /** Every result set the procedure returned, in order; each is an array of rows. */
  ResultSets: TRow[][];
  /** Output and input/output parameters, keyed by name. */
  OutputParameters: TOutput;
  /** The procedure's return value (SQL Server) or function result (Oracle), if any. */
  ReturnValue: unknown;
}

/**
 * How the server names the columns of each row. `undefined` (the default in the core client) sends nothing,
 * so the server keeps the database's own column names.
 */
export type NamingCase = 'None' | 'PascalCase' | 'CamelCase';

/**
 * How `Date` values in input parameters are written to JSON.
 * - `offset` (default): local time with its UTC offset, e.g. `2026-12-18T00:56:00.000+02:00`
 * - `utc`: ISO 8601 in UTC, e.g. `2026-12-17T22:56:00.000Z`
 * - `local`: local time with no offset, e.g. `2026-12-18T00:56:00.000`
 */
export type DateFormat = 'offset' | 'utc' | 'local';

/** Response formats the server can produce; `csv` and `xlsx` come back as file downloads. */
export type DbFormat = 'json' | 'bson' | 'xml' | 'csv' | 'xlsx' | 'razor' | (string & {});

export type QueryValues = Record<string, string | number | boolean | null | undefined>;

/** Settings shared by every call a client makes. */
export interface DbWebApiOptions {
  /** Prefix for relative stored procedure URLs, e.g. `https://server/api/` . */
  baseUrl?: string;
  /** Column naming the server should use. Sent as the `NamingCase` query string. */
  namingCase?: NamingCase;
  /** How `Date` parameters are serialized. Defaults to `offset`. */
  dateFormat?: DateFormat;
  /** Fetch credentials mode. Defaults to `include`, so Windows/cookie authentication works across origins. */
  credentials?: RequestCredentials;
  /** Extra headers sent with every request. */
  headers?: Record<string, string>;
  /** Extra query string values sent with every request. */
  query?: QueryValues;
  /**
   * Turn arrays of objects into one array per property before sending, for Oracle PL/SQL associative array
   * parameters (see {@link flattenOracleParams}). Defaults to `false`.
   */
  flattenOracleArrays?: boolean;
  /** The fetch implementation to use. Defaults to the global `fetch`. */
  fetch?: typeof fetch;
}

/** Settings for one call; each one overrides the client's setting of the same name. */
export interface DbCallOptions {
  namingCase?: NamingCase;
  dateFormat?: DateFormat;
  headers?: Record<string, string>;
  query?: QueryValues;
  flattenOracleArrays?: boolean;
  /** Cancels the request. */
  signal?: AbortSignal;
}

export interface DbDownloadOptions extends DbCallOptions {
  /** The file name the server should suggest. Sent as the `FileName` query string. */
  fileName?: string;
  /** `POST` (default) sends the parameters in the body; `GET` sends them in the `JsonInput` query string. */
  method?: 'GET' | 'POST';
}

/** A file returned by {@link DbWebApiClient.download}. */
export interface DbDownload {
  blob: Blob;
  /** The file name from the `Content-Disposition` header, if the server sent one. */
  fileName: string | undefined;
  contentType: string | undefined;
}

export type DbHttpMethod = 'GET' | 'POST' | 'PUT' | 'DELETE';

/** A request described without sending it, so the fetch client and framework wrappers build requests the same way. */
export interface DbRequest {
  method: DbHttpMethod;
  url: string;
  headers: Record<string, string>;
  /** JSON text, or `undefined` for GET. */
  body: string | undefined;
  credentials: RequestCredentials;
}
