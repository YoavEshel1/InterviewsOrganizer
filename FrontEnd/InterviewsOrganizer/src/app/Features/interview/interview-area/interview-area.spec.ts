import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { vi } from 'vitest';
import { ConfirmationService } from '../../../shared/confirmation-dialog/confirmation.service';
import { InterviewForm } from '../interview-form/interview-form';
import { InterviewArea } from './interview-area';

describe('InterviewArea', () => {
  const confirmations = { confirm: vi.fn() };
  const interview = {
    id: 'i1', positionId: 'p1', date: '2026-11-29T00:00:00', feeling: 3 as const,
    interviewer: 'Alex', notes: 'Initial notes',
  };

  function setup() {
    TestBed.configureTestingModule({
      imports: [InterviewArea],
      providers: [provideHttpClient(), provideHttpClientTesting(), { provide: ConfirmationService, useValue: confirmations }],
    });
    const fixture = TestBed.createComponent(InterviewArea);
    fixture.componentRef.setInput('positionId', 'p1');
    const http = TestBed.inject(HttpTestingController);
    fixture.detectChanges();
    return { fixture, http };
  }

  beforeEach(() => confirmations.confirm.mockReset());

  it('renders the selected feeling in the header and updates the form from icon buttons', async () => {
    const { fixture, http } = setup();
    http.expectOne('/api/positions/p1/interviews').flush([interview]);
    await fixture.whenStable();
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('mat-expansion-panel-header mat-icon').textContent.trim()).toBe('sentiment_neutral');
    fixture.nativeElement.querySelector('mat-expansion-panel-header').click();
    fixture.detectChanges();
    const buttons: HTMLButtonElement[] = Array.from(fixture.nativeElement.querySelectorAll('.feeling-options button'));
    expect(buttons).toHaveLength(5);
    expect(buttons[0].querySelector('mat-icon')?.textContent?.trim()).toBe('sentiment_very_satisfied');
    buttons[0].click();
    fixture.detectChanges();
    const form = fixture.debugElement.query(By.directive(InterviewForm)).componentInstance as InterviewForm;
    expect(form['form'].controls.feeling.value).toBe(1);
    expect(buttons[0].getAttribute('aria-pressed')).toBe('true');
  });

  it('creates a local draft and posts only on save, then opens and reloads the new interview', async () => {
    const { fixture, http } = setup();
    http.expectOne('/api/positions/p1/interviews').flush([]);
    fixture.detectChanges();
    fixture.nativeElement.querySelector('button').click();
    fixture.detectChanges();
    http.expectNone((req) => req.method === 'POST');
    const form = fixture.debugElement.query(By.directive(InterviewForm)).componentInstance as InterviewForm;
    form['form'].patchValue({ date: new Date(2026, 10, 29), interviewer: 'Alex', notes: 'Notes' });
    form['save']();
    const post = http.expectOne((req) => req.method === 'POST');
    expect(post.request.url).toBe('/api/positions/p1/interviews');
    expect(post.request.body).toEqual({ date: '2026-11-29T00:00:00', feeling: 3, interviewer: 'Alex', notes: 'Notes' });
    post.flush(interview);
    fixture.detectChanges();
    TestBed.tick();
    http.expectOne('/api/positions/p1/interviews').flush([interview]);
    await fixture.whenStable();
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Initial notes');
    expect(fixture.nativeElement.querySelector('mat-expansion-panel').classList.contains('mat-expanded')).toBe(true);
  });

  it('loads the new position and reports failed requests without showing stale interviews', async () => {
    const { fixture, http } = setup();
    http.expectOne('/api/positions/p1/interviews').flush([interview]);
    fixture.detectChanges();
    fixture.componentRef.setInput('positionId', 'p2');
    fixture.detectChanges();
    TestBed.tick();
    http.expectOne('/api/positions/p2/interviews').flush('Failed', { status: 500, statusText: 'Error' });
    await fixture.whenStable();
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Could not load interviews');
    expect(fixture.nativeElement.textContent).not.toContain('Initial notes');
  });

  it('honors delete confirmation and sends the nested DELETE request', async () => {
    const { fixture, http } = setup();
    http.expectOne('/api/positions/p1/interviews').flush([interview]);
    fixture.detectChanges();
    confirmations.confirm.mockResolvedValueOnce(false);
    await fixture.componentInstance['delete']('i1');
    http.expectNone((req) => req.method === 'DELETE');
    confirmations.confirm.mockResolvedValueOnce(true);
    await fixture.componentInstance['delete']('i1');
    http.expectOne({ method: 'DELETE', url: '/api/positions/p1/interviews/i1' }).flush(null);
    fixture.detectChanges();
    TestBed.tick();
    http.expectOne('/api/positions/p1/interviews').flush([]);
  });

  it('keeps draft values on save failure and discards a confirmed draft without DELETE', async () => {
    const { fixture, http } = setup();
    http.expectOne('/api/positions/p1/interviews').flush([]);
    fixture.detectChanges();
    fixture.nativeElement.querySelector('button').click();
    fixture.detectChanges();
    const form = fixture.debugElement.query(By.directive(InterviewForm)).componentInstance as InterviewForm;
    form['form'].patchValue({ notes: 'Keep this', date: new Date(2026, 10, 29) });
    form['save']();
    http.expectOne({ method: 'POST', url: '/api/positions/p1/interviews' })
      .flush('Save failed', { status: 400, statusText: 'Bad Request' });
    fixture.detectChanges();
    expect(form['form'].controls.notes.value).toBe('Keep this');
    expect(fixture.nativeElement.textContent).toContain('Save failed');
    confirmations.confirm.mockResolvedValueOnce(true);
    await fixture.componentInstance['delete'](null);
    http.expectNone((req) => req.method === 'DELETE');
  });

  it('keeps multiple panels open and preserves unsaved input when the list reloads', async () => {
    const { fixture, http } = setup();
    const second = { ...interview, id: 'i2', notes: 'Second' };
    http.expectOne('/api/positions/p1/interviews').flush([interview, second]);
    await fixture.whenStable();
    fixture.detectChanges();
    const headers: HTMLElement[] = Array.from(fixture.nativeElement.querySelectorAll('mat-expansion-panel-header'));
    headers[0].click();
    headers[1].click();
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelectorAll('mat-expansion-panel.mat-expanded')).toHaveLength(2);
    const form = fixture.debugElement.queryAll(By.directive(InterviewForm))[0].componentInstance as InterviewForm;
    form['form'].controls.notes.setValue('Unsaved');
    form['form'].controls.notes.markAsDirty();
    fixture.componentInstance['reload']();
    fixture.detectChanges();
    TestBed.tick();
    http.expectOne('/api/positions/p1/interviews').flush([interview, second]);
    await fixture.whenStable();
    fixture.detectChanges();
    expect(form['form'].controls.notes.value).toBe('Unsaved');
    expect(fixture.nativeElement.querySelectorAll('mat-expansion-panel.mat-expanded')).toHaveLength(2);
  });

  it('updates an interview, accepts the DTO response and reloads the list', async () => {
    const { fixture, http } = setup();
    http.expectOne('/api/positions/p1/interviews').flush([interview]);
    await fixture.whenStable();
    fixture.detectChanges();
    const form = fixture.debugElement.query(By.directive(InterviewForm)).componentInstance as InterviewForm;
    form['form'].controls.notes.setValue('Updated');
    form['form'].controls.notes.markAsDirty();
    form['save']();
    const request = http.expectOne({ method: 'PUT', url: '/api/positions/p1/interviews/i1' });
    expect(request.request.body.notes).toBe('Updated');
    request.flush({ date: interview.date, feeling: 3, interviewer: 'Alex', notes: 'Updated' });
    fixture.detectChanges();
    TestBed.tick();
    http.expectOne('/api/positions/p1/interviews').flush([{ ...interview, notes: 'Updated' }]);
    await fixture.whenStable();
    fixture.detectChanges();
    expect(form['form'].pristine).toBe(true);
    expect(fixture.nativeElement.textContent).toContain('Updated');
  });
});
