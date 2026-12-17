/*
 * Public API of dbwebapi-client-angular
 */
export { DbWebApiClient } from './lib/client';
export { DB_WEBAPI_CONFIG, DEFAULT_DB_WEBAPI_CONFIG, provideDbWebApi, type DbWebApiConfig } from './lib/config';
export { dbResource, type DbResourceRequest } from './lib/resource';
export { toDbError } from './lib/errors';
export { DbwebapiClientModule } from './lib/module';

// The core's types and helpers, so apps need only one import.
export {
  DbError, isDbError, flattenOracleParams, formatDate, toJson, utcDate,
  type DbCallOptions, type DbDownload, type DbDownloadOptions, type DbErrorBody, type DbFormat, type DbParameters,
  type DateFormat, type NamingCase, type StoredProcedureResponse,
} from 'dbwebapi-client';
