import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { InterviewService } from './interview.service';

describe('InterviewService', () => {
  it('uses the nested position URL and full DTO for update and delete', () => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    const service = TestBed.inject(InterviewService);
    const http = TestBed.inject(HttpTestingController);
    const values = { date: '2026-11-29T00:00:00', feeling: 3 as const, interviewer: null, notes: null };
    service.updateInterview('p/1', 'i/1', values).subscribe((response) => expect(response).toEqual(values));
    const update = http.expectOne('/api/positions/p%2F1/interviews/i%2F1');
    expect(update.request.method).toBe('PUT');
    expect(update.request.body).toEqual(values);
    update.flush(values);
    service.deleteInterview('p/1', 'i/1').subscribe();
    http.expectOne({ method: 'DELETE', url: '/api/positions/p%2F1/interviews/i%2F1' }).flush(null);
    http.verify();
  });

  it('fetches reactively when the position or refresh token changes', () => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    const service = TestBed.inject(InterviewService);
    const http = TestBed.inject(HttpTestingController);
    const id = signal('');
    const refresh = signal(0);
    const resource = TestBed.runInInjectionContext(() => service.getInterviewsByPosition(id, refresh));
    TestBed.tick();
    http.expectNone(() => true);
    id.set('p1');
    TestBed.tick();
    http.expectOne('/api/positions/p1/interviews').flush([]);
    refresh.set(1);
    TestBed.tick();
    http.expectOne('/api/positions/p1/interviews').flush([]);
    expect(resource.value()).toEqual([]);
    http.verify();
  });
});
