import { ApplicationRef, Injector, runInInjectionContext, signal } from '@angular/core';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';
import { DbError } from 'dbwebapi-client';
import { DbWebApiClient } from './client';
import { DbwebapiClientModule } from './module';
import { provideDbWebApi } from './config';
import { dbResource } from './resource';
import { toDbError } from './errors';

describe('DbWebApiClient (Angular)', () => {
  let http: HttpTestingController;
  let db: DbWebApiClient;

  function setup(...providers: unknown[]) {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting(), ...(providers as never[])],
    });
    http = TestBed.inject(HttpTestingController);
    db = TestBed.inject(DbWebApiClient);
  }

  afterEach(() => http.verify());

  it('is injectable with no configuration and keeps the 1.x defaults', async () => {
    setup();
    const result = firstValueFrom(db.execute('https://srv/sp', { a: 1 }));
    const req = http.expectOne('https://srv/sp?NamingCase=CamelCase');
    expect(req.request.method).toBe('POST');
    expect(req.request.withCredentials).toBe(true);
    expect(req.request.body).toBe('{"a":1}');
    expect(req.request.headers.get('Content-Type')).toBe('application/json; charset=utf-8');
    req.flush({ ResultSets: [[{ id: 1 }]], OutputParameters: {}, ReturnValue: 0 });
    expect((await result).ResultSets[0]).toEqual([{ id: 1 }]);
  });

  it('uses the base URL and settings from provideDbWebApi()', async () => {
    setup(provideDbWebApi({ baseUrl: 'https://srv/api/', namingCase: undefined, credentials: 'same-origin', dateFormat: 'utc' }));
    const result = firstValueFrom(db.query<{ id: number }>('MyDb.dbo.get_people', { when: new Date(Date.UTC(2026, 0, 2)) }));
    const req = http.expectOne((r) => r.url.startsWith('https://srv/api/MyDb.dbo.get_people'));
    expect(req.request.method).toBe('GET');
    expect(req.request.url).toBe('https://srv/api/MyDb.dbo.get_people?JsonInput=' + encodeURIComponent('{"when":"2026-01-02T00:00:00.000Z"}'));
    expect(req.request.withCredentials).toBe(false);
    req.flush({ ResultSets: [], OutputParameters: {}, ReturnValue: null });
    await result;
  });

  it('turns a Web API 2 error body into a DbError', async () => {
    setup();
    const result = firstValueFrom(db.execute('sp'));
    http.expectOne(() => true).flush({ ExceptionMessage: 'Boom', ExceptionType: 'SqlException' }, { status: 500, statusText: 'Server Error' });
    const error = await result.catch((e: unknown) => e);
    expect(error).toBeInstanceOf(DbError);
    expect((error as DbError).message).toBe('Boom');
    expect((error as DbError).status).toBe(500);
  });

  it('reports bad bulk input as an Observable error without sending anything', async () => {
    setup();
    await expect(firstValueFrom(db.bulkExecute('sp', []))).rejects.toThrow(TypeError);
    http.expectNone(() => true);
  });

  it('bulkExecute posts an array', async () => {
    setup();
    const result = firstValueFrom(db.bulkExecute('sp', [{ a: 1 }, { a: 2 }]));
    const req = http.expectOne(() => true);
    expect(req.request.body).toBe('[{"a":1},{"a":2}]');
    req.flush([{ ReturnValue: 1 }, { ReturnValue: 2 }]);
    expect((await result).length).toBe(2);
  });

  it('download() returns the Blob and the file name, and reads error text out of a Blob', async () => {
    setup(provideDbWebApi({ namingCase: undefined }));
    const ok = firstValueFrom(db.download('sp', { a: 1 }, 'csv', { fileName: 'people' }));
    const req = http.expectOne('sp?format=csv&FileName=people');
    expect(req.request.responseType).toBe('blob');
    req.flush(new Blob(['a,b']), { headers: { 'Content-Disposition': 'attachment; filename=people.csv', 'Content-Type': 'text/csv' } });
    const file = await ok;
    expect(file.fileName).toBe('people.csv');
    expect(await file.blob.text()).toBe('a,b');

    const failed = firstValueFrom(db.download('sp', {}, 'xlsx'));
    http.expectOne(() => true).flush(new Blob(['{"ExceptionMessage":"No rows"}'], { type: 'application/json' }),
      { status: 400, statusText: 'Bad Request', headers: { 'Content-Type': 'application/json' } });
    const error = (await failed.catch((e: unknown) => e)) as DbError;
    expect(error).toBeInstanceOf(DbError);
    expect(error.message).toBe('No rows');
  });

  it('keeps the deprecated 1.x post() with Oracle flattening', async () => {
    setup();
    const result = firstValueFrom(db.post('sp', { items: [{ id: 1 }, { id: 2 }] }, true));
    const req = http.expectOne(() => true);
    expect(JSON.parse(req.request.body as string)).toEqual({ id: [1, 2] });
    req.flush({});
    await result;
  });

  it('DbwebapiClientModule.forRoot() still configures the client', () => {
    TestBed.configureTestingModule({
      imports: [DbwebapiClientModule.forRoot({ baseUrl: '/api' })],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    http = TestBed.inject(HttpTestingController);
    expect(TestBed.inject(DbWebApiClient).config.baseUrl).toBe('/api');
  });

  it('dbResource() runs the procedure and runs it again when a signal changes', async () => {
    setup(provideDbWebApi({ baseUrl: '/api', namingCase: undefined }));
    const minId = signal(1);
    const people = runInInjectionContext(TestBed.inject(Injector), () =>
      dbResource<{ id: number }>(() => (minId() > 0 ? { sp: 'get_people', params: { min_id: minId() } } : undefined)));
    const appRef = TestBed.inject(ApplicationRef);

    TestBed.tick();
    let req = http.expectOne('/api/get_people');
    expect(req.request.method).toBe('POST');
    expect(req.request.body).toBe('{"min_id":1}');
    req.flush({ ResultSets: [[{ id: 1 }]], OutputParameters: {}, ReturnValue: 0 });
    await appRef.whenStable();
    expect(people.value()?.ResultSets[0]).toEqual([{ id: 1 }]);

    minId.set(2);
    TestBed.tick();
    req = http.expectOne('/api/get_people');
    expect(req.request.body).toBe('{"min_id":2}');
    req.flush({ ExceptionMessage: 'Nope' }, { status: 500, statusText: 'Error' });
    await appRef.whenStable();
    expect(toDbError(people.error()).message).toBe('Nope');

    minId.set(0);
    TestBed.tick();
    http.expectNone(() => true);
  });
});
