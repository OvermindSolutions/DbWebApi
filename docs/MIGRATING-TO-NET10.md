# DbWebApi 2.0: .NET 10 and ASP.NET Core

DbWebApi 2.0 targets **.NET 10 (LTS)** and runs on **ASP.NET Core**. Version 1.x targeted .NET Framework 4.0/4.5 and ASP.NET Web API 2.
The URL scheme, query string conventions (`format`, `NamingCase`, `ResultSet`, `FileName`, `JsonInput`, `callback`, `RazorTemplate`, ...) and the JSON/XML/CSV response shapes are unchanged, so existing clients keep working.

To move to .NET 11 later, change `<TargetFramework>` in [`Directory.Build.props`](../Directory.Build.props).

## Repository layout

| Path | What it is |
| --- | --- |
| `Server/DbParallel.DataAccess` | The DataBooster DataAccess library (Apache-2.0), ported from [DataBooster/DataAccess](https://github.com/DataBooster/DataAccess). Its NuGet packages only target .NET Framework 4.0, so its source now lives here. `ClientModels/` builds the response models alone for clients. |
| `Server/DataBooster.DbWebApi` | The DbWebApi library. `DataBooster.DbWebApi.csproj` builds for SQL Server, `DataBooster.DbWebApi.Oracle.csproj` for Oracle. |
| `Server/Sample/MyDbWebApi` | Sample ASP.NET Core server. `dotnet run` (SQL Server) or `dotnet run -p:DbProvider=Oracle`. |
| `Server/Tests` | Unit and integration tests. |
| `Client/Net`, `Client/CommandLine` | .NET client library and the `webapi-client` command-line tool. |

Build and test everything with:

```
dotnet build DbWebApi.slnx
DBWEBAPI_TEST_SQLSERVER="Server=localhost,1433;User Id=sa;Password=...;TrustServerCertificate=true" dotnet test --solution DbWebApi.slnx
```

The integration tests create a `DbWebApiTest` database on that server; without the variable they are skipped. A disposable server: `docker run -e ACCEPT_EULA=Y -e MSSQL_SA_PASSWORD=... -p 1433:1433 mcr.microsoft.com/mssql/server:2022-latest`.

## Upgrading a server

**Startup** (`Program.cs`) replaces `WebApiConfig.Register`:

```csharp
ConfigHelper.Configure(builder.Configuration);       // connection string etc. from appsettings.json
builder.Services.AddControllers().AddDbWebApi();      // was: config.RegisterDbWebApi();
// builder.Services.AddControllers().AddDbWebApi(o => o.SupportJsonp = false);   // was: RegisterDbWebApi(supportJsonp: false)
```

**Controller**: derive from `ControllerBase`, return `IActionResult`, and bind the body with `[FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)]`:

```csharp
[AcceptVerbs("GET", "POST", "PUT", "DELETE")]
[Route("{sp}/{ext:regex(^(json|bson|xml|csv|xlsx|jsonp|razor)$)?}")]
public IActionResult DynExecute(string sp, [FromBody(EmptyBodyBehavior = EmptyBodyBehavior.Allow)] InputParameters allParameters)
{
    allParameters = InputParameters.SupplementFromQueryString(allParameters, Request);
    return this.DynExecuteDbApi(sp, allParameters);
}
```

**Configuration** moves from `Web.config` to `appsettings.json`:

```json
{
  "ConnectionStrings": { "DataBooster.DbWebApi.MainConnection": "Server=...;Database=...;Integrated Security=true" },
  "DataBooster.DbWebApi": {
    "ProviderName": "Microsoft.Data.SqlClient",
    "MainPackage": "",
    "DetectDdlChangesProc": "SAMPLEDB.dbo.DBWEBAPI_DETECT_DDL_CHANGES"
  }
}
```

`ProviderName` is optional; the SQL Server build defaults to Microsoft.Data.SqlClient and the Oracle build to ODP.NET Core. Old names `System.Data.SqlClient` and `Oracle.DataAccess.Client` are mapped to those drivers.

**Authentication**: the sample uses Windows sign-in through `Microsoft.AspNetCore.Authentication.Negotiate` (set `MyDbWebApi:WindowsAuthentication` to `false` to plug in another scheme). `DbWebApiAuthorizeAttribute` is now an MVC filter that resolves `IDbWebApiAuthorization` from dependency injection.

## What changed

- **Drivers**: SQL Server uses Microsoft.Data.SqlClient; Oracle uses Oracle.ManagedDataAccess.Core. The unmanaged ODP.NET and DataDirect builds were removed (no modern .NET drivers), as were the .NET Framework 4.0 builds and strong-name keys.
- **JSON** still uses Newtonsoft.Json, configured so property and column names are written exactly as before (ASP.NET Core would otherwise camel-case them).
- **Content negotiation**: `?format=`, the `{ext}` route value, a JSONP `callback` query string, then the `Accept` header (browsers' `Accept` headers are honoured, as in Web API 2).
- **JSONP**: the callback must be a JavaScript identifier path (e.g. `app.onData`); anything else gets HTTP 400. A non-numeric `jsonpState` is written as a quoted string.
- **Razor**: templates are compiled with RazorEngineCore. C# only (VB.NET Razor is gone); `RazorEncoding=Html` HTML-encodes `@` output. Compiled templates are cached (up to 512).
- **Form posts**: `application/x-www-form-urlencoded` and `multipart/form-data` bind flat name/value pairs; uploaded files become `byte[]` parameters. jQuery-style nested names (`a[b]=1`) are no longer expanded.
- **BSON**: response only (`application/bson`); BSON request bodies are not read.
- **XML .NET type schema** (`XmlTypeSchema=Net`) writes and reads scalar values only, from a fixed list of types. The old `NetDataContractSerializer` could create any type and was removed from .NET.
- **Errors**: put `[DbWebApiHttpError]` on your controller (the sample does) to keep the Web API 2 error body (`Message`, `ExceptionMessage`, `ExceptionType`, `StackTrace`) that the .NET, PowerShell and Angular clients read. `DbWebApiOptions.IncludeErrorDetailPolicy` replaces `IncludeErrorDetailPolicy` and defaults to local requests only.
- **Query strings** are cached per request; `WebApiExtensions.QueryStringCacheLifetime` is obsolete and ignored.
- **CSV** still streams rows as they are read. CsvHelper is pinned to 33.x, the last version with the configuration API DbWebApi exposes (`DbWebApiOptions.CsvConfiguration`).
- **Packaging**: `dotnet pack` replaces the NuGet.exe batch files. The command-line client is a .NET tool (`webapi-client`).
- **CORS**: the sample exposes `Content-Disposition` to cross-origin pages so JavaScript can read download file names.
- **JavaScript clients**: rebuilt for 2.0; see [Client/web](../Client/web/README.md).
