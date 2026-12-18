/** The error body ASP.NET Web API 2 and the DbWebApi `[DbWebApiHttpError]` filter send. */
export interface DbErrorBody {
  Message?: string;
  ExceptionMessage?: string;
  ExceptionType?: string;
  StackTrace?: string;
  InnerException?: DbErrorBody;
  [name: string]: unknown;
}

/** A failed DbWebApi call: an HTTP error status, or a network failure (`status` 0). */
export class DbError extends Error {
  override readonly name = 'DbError';
  /** HTTP status, or 0 when no response arrived. */
  readonly status: number;
  readonly statusText: string;
  readonly url: string;
  /** The parsed JSON error body, when the server sent JSON. */
  readonly body: DbErrorBody | undefined;
  /** The raw response text, when the body was not JSON (a proxy error page, for example). */
  readonly text: string | undefined;

  constructor(init: { status: number; statusText?: string; url?: string; body?: DbErrorBody; text?: string; message?: string; cause?: unknown }) {
    super(init.message ?? DbError.describe(init), init.cause === undefined ? undefined : { cause: init.cause });
    this.status = init.status;
    this.statusText = init.statusText ?? '';
    this.url = init.url ?? '';
    this.body = init.body;
    this.text = init.text;
  }

  /** The server's `ExceptionMessage`, else its `Message`. */
  get exceptionMessage(): string | undefined { return this.body?.ExceptionMessage ?? this.body?.Message; }
  get exceptionType(): string | undefined { return this.body?.ExceptionType; }
  get stackTrace(): string | undefined { return this.body?.StackTrace; }

  /** Builds a `DbError` from a response's status, `Content-Type` and body text. */
  static fromResponse(status: number, statusText: string, url: string, contentType: string | null | undefined, text: string): DbError {
    let body: DbErrorBody | undefined;
    const looksJson = /json/i.test(contentType ?? '') || /^\s*[{[]/.test(text);
    if (looksJson && text) {
      try {
        const parsed: unknown = JSON.parse(text);
        if (parsed && typeof parsed === 'object' && !Array.isArray(parsed)) body = parsed as DbErrorBody;
      } catch {
        // Not JSON after all; keep the text.
      }
    }
    return new DbError({ status, statusText, url, body, text: body ? undefined : text });
  }

  private static describe(init: { status: number; statusText?: string; body?: DbErrorBody; text?: string }): string {
    const fromBody = init.body?.ExceptionMessage ?? init.body?.Message ??
      (typeof init.body?.['title'] === 'string' ? (init.body['title'] as string) : undefined);
    if (fromBody) return fromBody;
    const text = init.text?.trim();
    if (text && text.length <= 300 && !text.startsWith('<')) return text;
    return init.status ? `HTTP ${init.status}${init.statusText ? ' ' + init.statusText : ''}` : 'Network error';
  }
}

export function isDbError(value: unknown): value is DbError {
  return value instanceof DbError;
}
