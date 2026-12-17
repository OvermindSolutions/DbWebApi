# dbwebapi-client-angular

Angular 22 client for [DbWebApi](https://github.com/OvermindSolutions/DbWebApi), built on
[`dbwebapi-client`](https://www.npmjs.com/package/dbwebapi-client). Requests go through Angular's `HttpClient`, so your interceptors apply.

```sh
npm install dbwebapi-client-angular dbwebapi-client
```

```ts
// app.config.ts
import { provideHttpClient } from '@angular/common/http';
import { provideDbWebApi } from 'dbwebapi-client-angular';

export const appConfig: ApplicationConfig = {
  providers: [provideHttpClient(), provideDbWebApi({ baseUrl: 'https://server/api/' })],
};
```

## Observables

```ts
import { DbWebApiClient } from 'dbwebapi-client-angular';

@Injectable({ providedIn: 'root' })
export class PeopleService {
  private readonly db = inject(DbWebApiClient);

  people(minId: number) {
    return this.db.execute<Person>('MyDb.dbo.get_people', { min_id: minId }).pipe(map((r) => r.ResultSets[0]));
  }

  exportPeople() {
    return this.db.download('MyDb.dbo.get_people', {}, 'xlsx', { fileName: 'people' });
  }
}
```

`execute`, `query`, `bulkExecute`, `download` and `send` work as in the core package and fail with a `DbError`.

## Signals

`dbResource()` wraps Angular's `httpResource()` and calls the procedure again whenever the signals it reads change.
Return `undefined` to skip the call.

```ts
@Component({
  template: `
    @if (people.error(); as error) { <p>{{ toDbError(error).message }}</p> }
    @for (p of people.value()?.ResultSets?.[0] ?? []; track p.person_id) { <li>{{ p.full_name }}</li> }
  `,
})
export class PeopleList {
  readonly minId = signal(1);
  readonly people = dbResource<Person>(() => ({ sp: 'MyDb.dbo.get_people', params: { min_id: this.minId() } }));
  readonly toDbError = toDbError;
}
```

## Defaults

As in 1.x, the Angular package asks for camel-cased column names (`namingCase: 'CamelCase'`) and sends credentials.
Override either in `provideDbWebApi()`.

Upgrading from 1.x (`dbwebapi-client` 1.1.0 for Angular 6): see the
[migration notes](https://github.com/OvermindSolutions/DbWebApi/tree/master/Client/web#angular-library-dbwebapi-client-110-angular-6).
