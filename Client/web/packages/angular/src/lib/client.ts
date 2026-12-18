import { HttpClient, HttpErrorResponse, HttpHeaders, type HttpResponse } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import {
  createDbRequest, parseContentDispositionFileName, DbError,
  type CreateRequestArgs, type DbCallOptions, type DbDownload, type DbDownloadOptions, type DbFormat,
  type DbParameters, type DbRequest, type StoredProcedureResponse,
} from 'dbwebapi-client';
import { Observable, catchError, from, map, switchMap, throwError } from 'rxjs';
import { DB_WEBAPI_CONFIG } from './config';
import { toDbError } from './errors';

/**
 * Calls DbWebApi stored procedures through Angular's `HttpClient`. Errors arrive as {@link DbError}.
 *
 * ```ts
 * private readonly db = inject(DbWebApiClient);
 * people$ = this.db.execute<Person>('MyDb.dbo.get_people', { min_id: 3 }).pipe(map((r) => r.ResultSets[0]));
 * ```
 */
@Injectable({ providedIn: 'root' })
export class DbWebApiClient {
  private readonly http = inject(HttpClient);
  /** The settings from {@link provideDbWebApi}, or the defaults. */
  readonly config = inject(DB_WEBAPI_CONFIG);

  /** Runs a stored procedure with a POST; the parameters go in the JSON body. */
  execute<TRow = Record<string, unknown>, TOutput = Record<string, unknown>>(
    sp: string, params?: DbParameters, options?: DbCallOptions,
  ): Observable<StoredProcedureResponse<TRow, TOutput>> {
    return this.send({ method: 'POST', sp, input: params ?? {} }, options);
  }

  /** Runs a stored procedure with a GET; the parameters go in the `JsonInput` query string. Use it for small inputs only. */
  query<TRow = Record<string, unknown>, TOutput = Record<string, unknown>>(
    sp: string, params?: DbParameters, options?: DbCallOptions,
  ): Observable<StoredProcedureResponse<TRow, TOutput>> {
    return this.send({ method: 'GET', sp, input: params }, options);
  }

  /** Runs a stored procedure once per parameter set, in one request. Results come back in the same order. */
  bulkExecute<TRow = Record<string, unknown>, TOutput = Record<string, unknown>>(
    sp: string, paramSets: readonly DbParameters[], options?: DbCallOptions,
  ): Observable<StoredProcedureResponse<TRow, TOutput>[]> {
    return this.send({ method: 'POST', sp, input: paramSets }, options);
  }

  /** Runs a stored procedure and returns the result as a file, such as `csv` or `xlsx`. */
  download(sp: string, params: DbParameters | undefined, format: DbFormat, options: DbDownloadOptions = {}): Observable<DbDownload> {
    const method = options.method ?? 'POST';
    return this.defer(() => this.createRequest(
      { method, sp, input: method === 'GET' ? params : (params ?? {}), format, fileName: options.fileName, accept: '*/*' }, options),
    ).pipe(
      switchMap((request) => this.http.request(request.method, request.url, {
        body: request.body,
        headers: new HttpHeaders(request.headers),
        withCredentials: request.credentials === 'include',
        responseType: 'blob',
        observe: 'response',
      }).pipe(catchError((error: unknown) => from(blobErrorToDbError(error)).pipe(switchMap((e) => throwError(() => e)))))),
      map((response: HttpResponse<Blob>) => ({
        blob: response.body ?? new Blob([]),
        fileName: parseContentDispositionFileName(response.headers.get('Content-Disposition')),
        contentType: response.headers.get('Content-Type') ?? undefined,
      })),
    );
  }

  /**
   * Sends any DbWebApi request and parses the JSON response. The other methods are shortcuts for this one.
   * Server and network failures arrive as {@link DbError}; bad input (an empty bulk array, say) as `TypeError`.
   */
  send<T>(args: CreateRequestArgs, options?: DbCallOptions): Observable<T> {
    return this.defer(() => this.createRequest(args, options)).pipe(
      switchMap((request) => this.http.request<T>(request.method, request.url, {
        body: request.body,
        headers: new HttpHeaders(request.headers),
        withCredentials: request.credentials === 'include',
        responseType: 'json',
      }).pipe(catchError((error: unknown) => throwError(() => toDbError(error))))),
    );
  }

  /** Describes the request a call would send, without sending it. */
  createRequest(args: CreateRequestArgs, options?: DbCallOptions): DbRequest {
    return createDbRequest(this.config, args, options);
  }

  /**
   * @deprecated Use {@link query}. Kept from 1.x: sends a GET to `spUrl` with no parameters.
   */
  get(spUrl: string): Observable<StoredProcedureResponse> {
    return this.query(spUrl);
  }

  /**
   * @deprecated Use {@link execute} or {@link bulkExecute}. Kept from 1.x.
   */
  post(spUrl: string, body: DbParameters | DbParameters[] | string | null, flattenAssociativeArrayParameters = false): Observable<StoredProcedureResponse> {
    return this.send({ method: 'POST', sp: spUrl, input: body ?? {} }, { flattenOracleArrays: flattenAssociativeArrayParameters });
  }

  /** Runs `factory` on subscription, so input errors (an empty bulk array, say) arrive as Observable errors. */
  private defer<T>(factory: () => T): Observable<T> {
    return new Observable<T>((subscriber) => {
      try {
        subscriber.next(factory());
        subscriber.complete();
      } catch (error) {
        subscriber.error(error);
      }
    });
  }
}

async function blobErrorToDbError(error: unknown): Promise<DbError> {
  if (error instanceof HttpErrorResponse && typeof Blob !== 'undefined' && error.error instanceof Blob) {
    const text = await error.error.text().catch(() => '');
    return DbError.fromResponse(error.status, error.statusText, error.url ?? '', error.headers?.get('Content-Type'), text);
  }
  return toDbError(error);
}
