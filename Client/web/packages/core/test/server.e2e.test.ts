// End-to-end tests against a running DbWebApi server with the test database.
// Start one with Server/Tests/DbWebApi.E2EHost, then: DBWEBAPI_E2E_URL=http://localhost:5089/ npm run test:e2e
import { describe, expect, it } from 'vitest';
import { DbError, DbWebApiClient } from '../src/index.js';

const baseUrl = (globalThis as { process?: { env: Record<string, string | undefined> } }).process?.env['DBWEBAPI_E2E_URL'];

interface Person { person_id: number; full_name: string; birth_date: string | null; salary: number | null }

describe.skipIf(!baseUrl)('DbWebApiClient against the .NET 10 server', () => {
  const db = new DbWebApiClient({ baseUrl });

  it('executes a procedure with POST and reads rows, output parameters and the return value', async () => {
    const result = await db.execute<Person, { out_count: number }>('DbWebApiTest.dbo.get_people', { min_id: 3 });
    expect(result.ResultSets[0]).toEqual([{ person_id: 3, full_name: 'Grace "Amazing" Hopper', birth_date: '1906-12-09T00:00:00', salary: null }]);
    expect(result.OutputParameters.out_count).toBe(1);
    expect(result.ReturnValue).toBe(7);
  });

  it('asks for camel-cased column names', async () => {
    const result = await db.execute<{ fullName: string }>('DbWebApiTest.dbo.get_people', { min_id: 3 }, { namingCase: 'CamelCase' });
    expect(result.ResultSets[0]![0]!.fullName).toBe('Grace "Amazing" Hopper');
  });

  it('sends GET parameters in JsonInput', async () => {
    const result = await db.query<never, { sum: number }>('DbWebApiTest.dbo.add_numbers', { a: 10, b: 20 });
    expect(result.OutputParameters.sum).toBe(30);
  });

  it('bulk-executes once per parameter set', async () => {
    const results = await db.bulkExecute<never, { sum: number }>('DbWebApiTest.dbo.add_numbers', [{ a: 1, b: 2 }, { a: 3, b: 4 }]);
    expect(results.map((r) => r.OutputParameters.sum)).toEqual([3, 7]);
  });

  it('passes an array of objects as a table-valued parameter', async () => {
    const result = await db.execute<{ total: number; item_count: number }>('DbWebApiTest.dbo.sum_tvp', { items: [{ n: 5 }, { n: 6 }, { n: 7 }] });
    expect(result.ResultSets[0]).toEqual([{ total: 18, item_count: 3 }]);
  });

  it('downloads CSV with the file name the server sets', async () => {
    const file = await db.download('DbWebApiTest.dbo.get_people', { min_id: 1 }, 'csv', { fileName: 'people' });
    expect(file.fileName).toBe('people.csv');
    expect(file.contentType).toMatch(/^text\/csv/);
    const lines = (await file.blob.text()).split('\r\n');
    expect(lines[0]).toBe('person_id,full_name,birth_date,salary');
    expect(lines[1]).toBe('1,Ada Lovelace,1815-12-10,1000.50');
  });

  it('downloads xlsx with GET', async () => {
    const file = await db.download('DbWebApiTest.dbo.get_people', { min_id: 1 }, 'xlsx', { method: 'GET', fileName: 'people' });
    expect(file.fileName).toBe('people.xlsx');
    const bytes = new Uint8Array(await file.blob.arrayBuffer());
    expect(String.fromCharCode(bytes[0]!, bytes[1]!)).toBe('PK'); // a zip container
  });

  it('reports a database error as a DbError with the server message', async () => {
    const error = await db.execute('DbWebApiTest.dbo.no_such_procedure').catch((e: unknown) => e);
    expect(error).toBeInstanceOf(DbError);
    const dbError = error as DbError;
    expect(dbError.status).toBeGreaterThanOrEqual(400);
    expect(dbError.message).toMatch(/no_such_procedure/i);
  });
});
