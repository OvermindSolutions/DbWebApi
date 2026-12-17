import { NgModule, type ModuleWithProviders } from '@angular/core';
import { provideDbWebApi, type DbWebApiConfig } from './config';

/**
 * @deprecated Use `provideDbWebApi()` with `provideHttpClient()`. Kept for one release so 1.x apps can upgrade in steps.
 * Unlike 1.x it does not provide `HttpClient`: add `provideHttpClient()` to the application's providers.
 */
@NgModule({})
export class DbwebapiClientModule {
  static forRoot(config?: DbWebApiConfig): ModuleWithProviders<DbwebapiClientModule> {
    return { ngModule: DbwebapiClientModule, providers: [provideDbWebApi(config)] };
  }
}
