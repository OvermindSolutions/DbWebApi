import { HttpErrorResponse } from '@angular/common/http';
import { DbError, type DbErrorBody } from 'dbwebapi-client';

/**
 * Turns whatever a failed call produced into a {@link DbError}. Use it on `resource.error()` from
 * {@link dbResource}, whose errors are Angular's `HttpErrorResponse`.
 */
export function toDbError(error: unknown): DbError {
  if (error instanceof DbError) return error;
  if (error instanceof HttpErrorResponse) {
    const status = error.status;
    const url = error.url ?? '';
    const payload: unknown = error.error;
    if (isJsonBody(payload)) {
      return new DbError({ status, statusText: error.statusText, url, body: payload as DbErrorBody });
    }
    if (typeof payload === 'string') {
      return DbError.fromResponse(status, error.statusText, url, error.headers?.get('Content-Type'), payload);
    }
    if (status === 0) {
      return new DbError({ status, url, message: `Could not reach ${url || 'the server'}`, cause: payload ?? error });
    }
    return new DbError({ status, statusText: error.statusText, url, cause: error });
  }
  return new DbError({ status: 0, message: error instanceof Error ? error.message : String(error), cause: error });
}

function isJsonBody(payload: unknown): payload is object {
  return typeof payload === 'object' && payload !== null &&
    !(typeof ProgressEvent !== 'undefined' && payload instanceof ProgressEvent) &&
    !(typeof Blob !== 'undefined' && payload instanceof Blob) &&
    !(payload instanceof Error);
}
