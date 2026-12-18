# dbwebapi-client-jquery

Keeps the 1.x DbWebApi jQuery plugin API (`$.postDb`, `$.getDb`, `$.appendJsonToUrl`, `$.utcDate`) working on jQuery 3 and 4,
on top of the `fetch`-based [`dbwebapi-client`](https://www.npmjs.com/package/dbwebapi-client).

## With a `<script>` tag

```html
<script src="jquery.min.js"></script>
<script src="dbwebapi-client.min.js"></script> <!-- dist/ in this package, or the DataBooster.DbWebApi.Client.JS NuGet package -->
<script>
  $.dbWebApi.configure({ baseUrl: 'https://server/api/' }); // optional

  $.postDb('MyDb.dbo.get_people', { min_id: 3 },
    (data) => console.log(data.ResultSets[0]),
    (xhr, status, message) => console.error(xhr.status, message));

  // or with promises
  const data = await $.getDb('MyDb.dbo.add_numbers', { a: 1, b: 2 });
</script>
```

The bundle includes the core client and also exposes it as `window.DbWebApi`.

## With a bundler

```ts
import $ from 'jquery';
import { installDbWebApi } from 'dbwebapi-client-jquery';

installDbWebApi($, { baseUrl: '/api/' });
```

Changes from 1.x are listed in the
[migration notes](https://github.com/OvermindSolutions/DbWebApi/tree/master/Client/web#jquery-plugin-109-alpha).
