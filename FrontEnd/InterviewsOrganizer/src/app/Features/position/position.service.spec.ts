import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ApplicationRef } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { PositionService } from './position.service';

describe('PositionService shared resources', () => {
  let service: PositionService;
  let http: HttpTestingController;
  const url = '/api/companies/c1/positions';
  const position = { id: 'p1', companyId: 'c1', title: 'Engineer', applyDate: null, status: 0 as const, notes: '' };
  const request = { title: 'Designer', applyDate: null, status: 0 as const, notes: '' };

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    service = TestBed.inject(PositionService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('shares one resource per company and keeps different companies independent', async () => {
    const first = service.getPositions('c1');
    expect(service.getPositions('c1')).toBe(first);
    const second = service.getPositions('c2');
    expect(second).not.toBe(first);
    TestBed.tick();
    http.expectOne(url).flush([position]);
    http.expectOne('/api/companies/c2/positions').flush([]);
    await TestBed.inject(ApplicationRef).whenStable();
    expect(first.value()).toEqual([position]);
    expect(second.value()).toEqual([]);
  });

  it('refreshes shared state only after each successful mutation', async () => {
    const resource = service.getPositions('c1');
    TestBed.tick();
    http.expectOne(url).flush([]);
    await TestBed.inject(ApplicationRef).whenStable();

    service.create('c1', request).subscribe();
    http.expectOne({ method: 'POST', url }).flush(position);
    TestBed.tick();
    http.expectOne({ method: 'GET', url }).flush([position]);
    await TestBed.inject(ApplicationRef).whenStable();
    expect(resource.value()).toEqual([position]);

    service.update('c1', 'p1', request).subscribe();
    http.expectOne({ method: 'PUT', url: `${url}/p1` }).flush(request);
    TestBed.tick();
    const updated = { ...position, ...request };
    http.expectOne({ method: 'GET', url }).flush([updated]);
    await TestBed.inject(ApplicationRef).whenStable();
    expect(resource.value()).toEqual([updated]);

    service.delete('c1', 'p1').subscribe();
    http.expectOne({ method: 'DELETE', url: `${url}/p1` }).flush(null);
    TestBed.tick();
    http.expectOne({ method: 'GET', url }).flush([]);
    await TestBed.inject(ApplicationRef).whenStable();
    expect(resource.value()).toEqual([]);
  });

  it('does not refresh or change state after a failed mutation', async () => {
    const resource = service.getPositions('c1');
    TestBed.tick();
    http.expectOne(url).flush([position]);
    await TestBed.inject(ApplicationRef).whenStable();
    let failed = false;
    service.delete('c1', 'p1').subscribe({ error: () => { failed = true; } });
    http.expectOne({ method: 'DELETE', url: `${url}/p1` }).flush('Failure', { status: 500, statusText: 'Error' });
    TestBed.tick();
    expect(failed).toBe(true);
    expect(resource.value()).toEqual([position]);
    http.expectNone(url);
  });

  it('exposes fetch errors and allows a retry', async () => {
    const resource = service.getPositions('c1');
    TestBed.tick();
    http.expectOne(url).flush('Failure', { status: 500, statusText: 'Error' });
    await TestBed.inject(ApplicationRef).whenStable();
    expect(resource.error()).toBeTruthy();
    expect(resource.hasValue()).toBe(false);
    service.refresh('c1');
    TestBed.tick();
    http.expectOne(url).flush([position]);
    await TestBed.inject(ApplicationRef).whenStable();
    expect(resource.value()).toEqual([position]);
  });
});
