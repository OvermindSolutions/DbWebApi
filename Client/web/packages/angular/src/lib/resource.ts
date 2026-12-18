import { httpResource, type HttpResourceOptions, type HttpResourceRef } from '@angular/common/http';
import { inject } from '@angular/core';
import { createDbRequest, type DbCallOptions, type DbParameters, type StoredProcedureResponse } from 'dbwebapi-client';
import { DB_WEBAPI_CONFIG } from './config';

/** What {@link dbResource} should call. Return `undefined` from the request function to skip the call. */
export interface DbResourceRequest extends DbCallOptions {
  sp: string;
  params?: DbParameters;
  /** `POST` (default) puts the parameters in the body; `GET` puts them in the `JsonInput` query string. */
  method?: 'GET' | 'POST';
}

/**
 * A signal-based resource that runs a stored procedure and runs it again whenever the signals read in
 * `request` change. Call it in an injection context (a field initializer or constructor).
 *
 * ```ts
 * minId = signal(3);
 * people = dbResource<Person>(() => ({ sp: 'MyDb.dbo.get_people', params: { min_id: this.minId() } }));
 * // template: @for (p of people.value()?.ResultSets[0]; track p.id) { ... }
 * ```
 *
 * `error()` holds Angular's `HttpErrorResponse`; pass it to {@link toDbError} for the server's message.
 */
export function dbResource<TRow = Record<string, unknown>, TOutput = Record<string, unknown>>(
  request: () => DbResourceRequest | undefined,
  options?: HttpResourceOptions<StoredProcedureResponse<TRow, TOutput>, unknown>,
): HttpResourceRef<StoredProcedureResponse<TRow, TOutput> | undefined> {
  const config = inject(DB_WEBAPI_CONFIG);
  return httpResource<StoredProcedureResponse<TRow, TOutput>>(() => {
    const call = request();
    if (!call) return undefined;
    const { sp, params, method = 'POST', ...callOptions } = call;
    const built = createDbRequest(config, { method, sp, input: method === 'GET' ? params : (params ?? {}) }, callOptions);
    return {
      url: built.url,
      method: built.method,
      body: built.body,
      headers: built.headers,
      withCredentials: built.credentials === 'include',
    };
  }, options);
}
