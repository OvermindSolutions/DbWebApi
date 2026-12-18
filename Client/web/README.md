# DbWebApi JavaScript clients

Version 2 of the JavaScript clients: one small TypeScript core with two thin wrappers on top.

| Package | Folder | What it is | Depends on |
| --- | --- | --- | --- |
| `dbwebapi-client` | [packages/core](packages/core) | `fetch`-based client: `execute`, `query`, `bulkExecute`, `download`; typed responses; `DbError`; Oracle array flattening; date formatting | nothing |
| `dbwebapi-client-angular` | [packages/angular](packages/angular) | `provideDbWebApi()`, an injectable `DbWebApiClient` returning Observables, and `dbResource()` for signals | core, Angular 22 |
| `dbwebapi-client-jquery` | [packages/jquery](packages/jquery) | `$.postDb` / `$.getDb` from the 1.x plugin, now running on the core; also a `<script>` bundle | core, jQuery 3 or 4 |

The 1.x jQuery plugin (`Client/Js/src`) and the Angular 6 library (`Client/Angular`) were replaced by these packages.
The NuGet package `DataBooster.DbWebApi.Client.JS` now ships the jQuery `<script>` bundle (see `Client/Js/nupkg`).

## Working on the packages

Needs Node.js 22.22 or later (Angular 22's minimum).

```sh
cd Client/web
npm ci
npm run build      # core, then jQuery shim and its <script> bundle, then the Angular package
npm test           # unit tests for all three (Vitest; the Angular ones through `ng test`)
```

### End-to-end tests

`packages/core/test/server.e2e.test.ts` calls a real server. Start the test host, which runs the sample server on Kestrel
against a SQL Server test database and signs every request in as a test user (so never deploy it):

```sh
# from the repository root, with a SQL Server you may create the DbWebApiTest database on
export DBWEBAPI_TEST_SQLSERVER="Server=localhost,1433;User Id=sa;Password=...;TrustServerCertificate=true"
dotnet run --project Server/Tests/DbWebApi.E2EHost -- 5089 &

cd Client/web
DBWEBAPI_E2E_URL=http://localhost:5089/ npm run test:e2e
```

Without `DBWEBAPI_E2E_URL` the end-to-end tests are skipped. CI runs them after the .NET tests.

## Upgrading from 1.x

### jQuery plugin (1.0.9-alpha)

Load the new bundle after jQuery; existing calls keep working:

```html
<script src="Scripts/jquery-4.1.0.min.js"></script>
<script src="Scripts/dbwebapi-client-2.0.0.min.js"></script>
```

What changed:

- Works with jQuery 3 and 4 (1.x broke on jQuery 4) and no longer needs the global `$`.
- Requests go through `fetch`, so `$.ajaxSetup()` and `$.ajaxPrefilter()` no longer apply to them. Set a base URL, headers or
  other options with `$.dbWebApi.configure({ ... })`.
- `$.postDb` / `$.getDb` return a jQuery promise (`.done`, `.fail`, `.always`, `.then`, `await`). The error callback still gets
  an object with `status`, `statusText`, `responseText` and `responseJSON`, plus `dbError` with the server's `ExceptionMessage`.
  It is not a real jqXHR.
- `$.jsonpDb` still works but is deprecated and logs a warning once. Use `$.getDb` or `$.postDb`: the server supports CORS with credentials.
- `jQuery.support.cors = true` is no longer set.
- The core client is available on the page as `window.DbWebApi` for new code.

### Angular library (`dbwebapi-client` 1.1.0, Angular 6)

The Angular package has a new name, `dbwebapi-client-angular`; the old name `dbwebapi-client` is now the framework-free core.

```sh
npm install dbwebapi-client-angular dbwebapi-client
```

```ts
// app.config.ts
export const appConfig: ApplicationConfig = {
  providers: [provideHttpClient(), provideDbWebApi({ baseUrl: 'https://server/api/' })],
};

// a component or service
private readonly db = inject(DbWebApiClient);
people$ = this.db.execute<Person>('MyDb.dbo.get_people', { min_id: 3 });
```

What changed:

- `DbwebapiClientModule.forRoot()` still works for this release but is deprecated, and it no longer brings in `HttpClient`:
  add `provideHttpClient()`.
- `DbWebApiClient` is now injectable (`inject(DbWebApiClient)`) and takes its base URL from `provideDbWebApi()`, so there is no
  `new DbWebApiClient(http, baseUrl)` and no need to subclass it.
- `get(spUrl)` and `post(spUrl, body, flatten)` remain as deprecated aliases of `query()` and `execute()`.
- Errors are `DbError` objects (an `Error` subclass with `status`, `body`, `exceptionMessage` and so on). Non-JSON error pages
  are kept as `text` instead of being copied one character per property.
- Importing the package no longer changes `Date.prototype.toJSON`. Dates in parameters are written with the UTC offset by
  default, as before; choose another style with `dateFormat: 'utc' | 'local'`.
- Column names are still camel-cased by default in the Angular package (`namingCase: 'CamelCase'`), as in 1.x. Pass
  `namingCase: undefined` to keep the database's names. The core and jQuery packages send no `NamingCase` by default, like the 1.x jQuery plugin.

## Server notes

- The sample server exposes the `Content-Disposition` header to cross-origin pages, so `download()` can read the file name.
  If you host DbWebApi yourself and call it from another origin, add `WithExposedHeaders("Content-Disposition")` to your CORS policy.
- Credentials (`credentials: 'include'`, the default) need a CORS policy with `AllowCredentials()` and explicit origins or
  `SetIsOriginAllowed`, as the sample has.

## Publishing

`npm run build`, then `npm publish` from `packages/core`, `packages/jquery` and `packages/angular/dist`. Publishing the
`dbwebapi-client` name needs the npm owner of that package (it was published from the original DataBooster repository).
