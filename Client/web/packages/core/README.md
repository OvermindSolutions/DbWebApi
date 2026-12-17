# dbwebapi-client

A small, dependency-free TypeScript client for [DbWebApi](https://github.com/OvermindSolutions/DbWebApi) servers, which
expose SQL Server and Oracle stored procedures over HTTP. It uses `fetch`, so it runs in browsers, Node.js 18+, Deno and Bun.

```sh
npm install dbwebapi-client
```

```ts
import { DbWebApiClient, DbError } from 'dbwebapi-client';

interface Person { person_id: number; full_name: string }

const db = new DbWebApiClient({ baseUrl: 'https://server/api/' });

// POST, parameters in the JSON body
const { ResultSets, OutputParameters, ReturnValue } =
  await db.execute<Person, { out_count: number }>('MyDb.dbo.get_people', { min_id: 3 });

// GET, parameters in the JsonInput query string (keep inputs small)
await db.query('MyDb.dbo.add_numbers', { a: 1, b: 2 });

// Run the procedure once per parameter set, in one request
const results = await db.bulkExecute('MyDb.dbo.add_numbers', [{ a: 1, b: 2 }, { a: 3, b: 4 }]);

// Files
const file = await db.download('MyDb.dbo.get_people', { min_id: 1 }, 'xlsx', { fileName: 'people' });
// file.blob, file.fileName ('people.xlsx'), file.contentType

try {
  await db.execute('MyDb.dbo.missing');
} catch (e) {
  if (e instanceof DbError) console.error(e.status, e.message, e.exceptionType, e.body);
}
```

## Options

Set on the client, or per call (the call wins):

| Option | Default | Meaning |
| --- | --- | --- |
| `baseUrl` | none | Prefix for relative procedure URLs. Joined with exactly one `/`. |
| `namingCase` | not sent | `'CamelCase'`, `'PascalCase'` or `'None'`: how the server names row columns. |
| `dateFormat` | `'offset'` | How `Date` parameters are written: `'offset'` (local time with UTC offset), `'utc'`, or `'local'` (no offset). |
| `flattenOracleArrays` | `false` | Turn arrays of objects into one array per property, for Oracle PL/SQL associative arrays. |
| `credentials` | `'include'` | Fetch credentials mode (client only). |
| `headers`, `query` | none | Extra headers and query string values. |
| `fetch` | global `fetch` | Your own fetch (client only). |
| `signal` | none | An `AbortSignal` to cancel the call (per call only). |

## Other exports

- `createDbRequest()` describes a request without sending it; framework wrappers use it so every client builds requests the same way.
- `flattenOracleParams()`, `formatDate()`, `toJson()`, `utcDate()`, `joinUrl()`, `appendQuery()`, `parseContentDispositionFileName()`.
