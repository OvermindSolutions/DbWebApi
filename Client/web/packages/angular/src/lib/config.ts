import { InjectionToken, makeEnvironmentProviders, type EnvironmentProviders } from '@angular/core';
import type { DbWebApiOptions } from 'dbwebapi-client';

/**
 * Settings for the Angular client. They are the core client's settings without `fetch`, because requests go
 * through Angular's `HttpClient` (so your interceptors see them).
 */
export type DbWebApiConfig = Omit<DbWebApiOptions, 'fetch'>;

/**
 * The defaults the 1.x Angular package used: camel-cased column names and credentials on every request.
 */
export const DEFAULT_DB_WEBAPI_CONFIG: DbWebApiConfig = {
  namingCase: 'CamelCase',
  credentials: 'include',
};

export const DB_WEBAPI_CONFIG = new InjectionToken<DbWebApiConfig>('DB_WEBAPI_CONFIG', {
  providedIn: 'root',
  factory: () => DEFAULT_DB_WEBAPI_CONFIG,
});

/**
 * Configures the DbWebApi client for the application. Add it next to `provideHttpClient()`:
 *
 * ```ts
 * bootstrapApplication(App, {
 *   providers: [provideHttpClient(), provideDbWebApi({ baseUrl: 'https://server/api/' })],
 * });
 * ```
 */
export function provideDbWebApi(config: DbWebApiConfig = {}): EnvironmentProviders {
  return makeEnvironmentProviders([
    { provide: DB_WEBAPI_CONFIG, useValue: { ...DEFAULT_DB_WEBAPI_CONFIG, ...config } },
  ]);
}
