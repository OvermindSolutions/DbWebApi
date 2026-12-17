/*!
 * DbWebApi client for jQuery 2.0 - https://github.com/OvermindSolutions/DbWebApi
 * MIT License
 */
import {
  DbError, DbWebApiClient, appendQuery, QueryNames, serializeInput, utcDate,
  type DbInput, type DbWebApiOptions,
} from 'dbwebapi-client';

/** What the error callback and `.fail()` receive first: the parts of a jqXHR that 1.x pages read. */
export interface DbXhrLike {
  readyState: 4;
  status: number;
  statusText: string;
  responseText: string | undefined;
  responseJSON: unknown;
  /** The full error, with the server's `ExceptionMessage`, `ExceptionType` and `StackTrace`. */
  dbError: DbError | Error;
  getResponseHeader(name: string): string | null;
}

export type DbSuccessCallback = (data: any, textStatus: 'success', xhr: DbXhrLike | undefined) => void;
export type DbErrorCallback = (xhr: DbXhrLike, textStatus: 'error', errorThrown: string) => void;

export interface DbWebApiJQuery {
  /** The core client the shim uses; replace its settings with {@link configure}. */
  client: DbWebApiClient;
  /** Replaces the client's settings, e.g. `$.dbWebApi.configure({ baseUrl: '/api/' })`. */
  configure(options: DbWebApiOptions): DbWebApiClient;
  DbError: typeof DbError;
}

declare global {
  interface JQueryStatic {
    /** POSTs `inputJson` to a stored procedure URL. An array runs the procedure once per element. */
    postDb(url: string, inputJson?: DbInput | null, successCallback?: DbSuccessCallback, errorCallback?: DbErrorCallback): JQuery.Promise<any>;
    /** GETs a stored procedure URL, with `inputJson` in the `JsonInput` query string. */
    getDb(url: string, inputJson?: DbInput | null, successCallback?: DbSuccessCallback, errorCallback?: DbErrorCallback): JQuery.Promise<any>;
    /** @deprecated JSONP. Use getDb or postDb: the server supports CORS with credentials. */
    jsonpDb(url: string, inputJson?: DbInput | null, successCallback?: (data: any) => void, errorCallback?: (...args: any[]) => void): JQuery.jqXHR;
    /** Adds the input as a JSON query string value (default name `JsonInput`). */
    appendJsonToUrl(url: string, inputObject?: DbInput | null, paramName?: string): string;
    /** Builds a `Date` from UTC parts; `month` is 1-12. */
    utcDate: typeof utcDate;
    dbWebApi: DbWebApiJQuery;
  }
}

/** The 1.x plugin's defaults: credentials on every request and the database's own column names. */
export const DEFAULT_JQUERY_OPTIONS: DbWebApiOptions = { credentials: 'include' };

const isEmpty = (input: DbInput | null | undefined): input is null | undefined | '' => input === undefined || input === null || input === '';

function toXhr(error: unknown): DbXhrLike {
  const db = error instanceof DbError ? error : undefined;
  return {
    readyState: 4,
    status: db?.status ?? 0,
    statusText: db?.statusText || 'error',
    responseText: db ? (db.text ?? (db.body ? JSON.stringify(db.body) : undefined)) : undefined,
    responseJSON: db?.body,
    dbError: error instanceof Error ? error : new Error(String(error)),
    getResponseHeader: () => null,
  };
}

/**
 * Adds `$.postDb`, `$.getDb`, `$.jsonpDb`, `$.appendJsonToUrl`, `$.utcDate` and `$.dbWebApi` to a jQuery instance.
 * The browser bundle calls this for `window.jQuery` on load; with a bundler, call it yourself:
 *
 * ```ts
 * import $ from 'jquery';
 * import { installDbWebApi } from 'dbwebapi-client-jquery';
 * installDbWebApi($, { baseUrl: '/api/' });
 * ```
 */
export function installDbWebApi($: JQueryStatic, options: DbWebApiOptions = {}): DbWebApiJQuery {
  let warnedJsonp = false;

  const api: DbWebApiJQuery = {
    client: new DbWebApiClient({ ...DEFAULT_JQUERY_OPTIONS, ...options }),
    configure(next: DbWebApiOptions) {
      api.client = new DbWebApiClient({ ...DEFAULT_JQUERY_OPTIONS, ...next });
      return api.client;
    },
    DbError,
  };

  function call(method: 'GET' | 'POST', url: string, input: DbInput | null | undefined,
    success?: DbSuccessCallback, failure?: DbErrorCallback): JQuery.Promise<any> {
    const deferred = $.Deferred();
    if (success) deferred.done(success);
    if (failure) deferred.fail(failure);

    let pending: Promise<unknown>;
    try {
      pending = api.client.send({ method, sp: url, input: isEmpty(input) ? (method === 'GET' ? undefined : {}) : input });
    } catch (error) {
      pending = Promise.reject(error);
    }
    // Block bodies on purpose: returning the Deferred (a thenable) would make this native promise adopt its rejection.
    pending.then(
      (data) => { deferred.resolve(data, 'success', undefined); },
      (error: unknown) => { deferred.reject(toXhr(error), 'error', error instanceof Error ? error.message : String(error)); },
    );
    return deferred.promise();
  }

  function appendJsonToUrl(url: string, inputObject?: DbInput | null, paramName?: string): string {
    if (isEmpty(inputObject)) return url;
    const json = typeof inputObject === 'string' ? inputObject : serializeInput(inputObject, { dateFormat: api.client.options.dateFormat });
    return appendQuery(url, { [paramName || QueryNames.jsonInput]: json });
  }

  $.extend({
    postDb: (url: string, inputJson?: DbInput | null, s?: DbSuccessCallback, e?: DbErrorCallback) => call('POST', url, inputJson, s, e),
    getDb: (url: string, inputJson?: DbInput | null, s?: DbSuccessCallback, e?: DbErrorCallback) => call('GET', url, inputJson, s, e),
    jsonpDb(url: string, inputJson?: DbInput | null, success?: (data: any) => void, error?: (...args: any[]) => void) {
      if (!warnedJsonp) {
        warnedJsonp = true;
        console.warn('$.jsonpDb is deprecated and will be removed: use $.getDb or $.postDb, which use CORS.');
      }
      return $.ajax({ type: 'GET', url: appendJsonToUrl(url, inputJson), dataType: 'jsonp', success, error });
    },
    appendJsonToUrl,
    utcDate,
    dbWebApi: api,
  });
  return api;
}

export { DbError, DbWebApiClient };
