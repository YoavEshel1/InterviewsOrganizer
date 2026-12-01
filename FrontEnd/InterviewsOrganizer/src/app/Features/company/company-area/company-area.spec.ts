import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { routes } from '../../../app.routes';
import { AuthService } from '../../../core/auth/auth.service';
import { PositionArea } from '../../position/position-area/position-area';
import { CompanyService } from '../companyService';
import { CompanyArea } from './company-area';
import { CompanyForm } from '../company-form/company-form';
import { ConfirmationService } from '../../../shared/confirmation-dialog/confirmation.service';
import { vi } from 'vitest';
import { PositionService } from '../../position/position.service';
import { InterviewService } from '../../interview/interview.service';

describe('CompanyArea', () => {
  let component: CompanyArea;
  let fixture: ComponentFixture<CompanyArea>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CompanyArea],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();

    fixture = TestBed.createComponent(CompanyArea);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('isCreatingCompany', true);
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('updates the grid when the right column opens and closes', async () => {
    const grid: HTMLElement = fixture.nativeElement.querySelector('.company-area-grid');
    expect(grid.classList.contains('has-right-column')).toBe(false);

    await component.onStartCreatePosition();
    fixture.detectChanges();
    expect(grid.classList.contains('has-right-column')).toBe(true);

    await component.closeRightColumn();
    fixture.detectChanges();
    expect(grid.classList.contains('has-right-column')).toBe(false);
  });
});

describe('CompanyArea routing', () => {
  it('renders existing companies with one shared positions request for the summary and list', async () => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter(routes),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: AuthService, useValue: { isAuthenticated: () => true } },
        { provide: InterviewService, useValue: { getInterviewsByPosition: () => ({
          hasValue: () => true, isLoading: () => false, value: () => [], error: () => null,
        }) } },
      ],
    });

    const company = { id: 'c1', name: 'Acme', positions: [] };
    const service = TestBed.inject(CompanyService);
    const http = TestBed.inject(HttpTestingController);
    TestBed.tick();
    http.expectOne('/api/companies').flush([company]);

    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/companies/c1');
    harness.detectChanges();

    const areaElement = harness.routeDebugElement?.query(By.directive(CompanyArea));
    expect(areaElement).toBeTruthy();
    const area = areaElement!.componentInstance as CompanyArea;
    expect(area.isCreatingCompany()).toBe(false);
    expect(harness.routeNativeElement?.querySelector('app-company-form')).not.toBeNull();
    expect(harness.routeNativeElement?.querySelector('.middle-column-card')).not.toBeNull();
    expect(service.selectedCompany()?.id).toBe('c1');

    const positionArea = harness.routeDebugElement?.query(By.directive(PositionArea));
    expect(positionArea).toBeTruthy();
    http.expectOne('/api/companies/c1/positions').flush([
      { id: 'p1', title: 'Engineer', companyId: 'c1', applyDate: '2026-11-26', status: 0 },
    ]);
    await harness.fixture.whenStable();
    harness.detectChanges();
    expect(harness.routeNativeElement?.querySelector('app-company-item')?.textContent).toContain('Engineer');
    expect(harness.routeNativeElement?.querySelector('app-position-list')?.textContent).toContain('Engineer');

    const positions = positionArea!.injector.get(PositionService);
    const request = { title: 'Designer', applyDate: null, status: 0 as const, notes: '' };
    positions.create('c1', request).subscribe();
    http.expectOne({ method: 'POST', url: '/api/companies/c1/positions' }).flush({
      id: 'p2', companyId: 'c1', ...request,
    });
    TestBed.tick();
    http.expectOne('/api/companies/c1/positions').flush([{ id: 'p2', companyId: 'c1', ...request }]);
    await harness.fixture.whenStable();
    harness.detectChanges();
    expect(harness.routeNativeElement?.querySelector('app-company-item')?.textContent).toContain('Designer');
    expect(harness.routeNativeElement?.querySelector('app-position-list')?.textContent).toContain('Designer');

    positions.update('c1', 'p2', { ...request, title: 'Lead' }).subscribe();
    http.expectOne({ method: 'PUT', url: '/api/companies/c1/positions/p2' }).flush({ ...request, title: 'Lead' });
    TestBed.tick();
    http.expectOne('/api/companies/c1/positions').flush([{ id: 'p2', companyId: 'c1', ...request, title: 'Lead' }]);
    await harness.fixture.whenStable();
    harness.detectChanges();
    expect(harness.routeNativeElement?.querySelector('app-company-item')?.textContent).toContain('Lead');
    expect(harness.routeNativeElement?.querySelector('app-position-list')?.textContent).toContain('Lead');

    positions.delete('c1', 'p2').subscribe();
    http.expectOne({ method: 'DELETE', url: '/api/companies/c1/positions/p2' }).flush(null);
    TestBed.tick();
    http.expectOne('/api/companies/c1/positions').flush([]);
    await harness.fixture.whenStable();
    harness.detectChanges();
    expect(harness.routeNativeElement?.querySelector('app-company-item')?.textContent).toContain('No positions defined');
    expect(harness.routeNativeElement?.querySelector('app-position-list')?.textContent).not.toContain('Lead');
  });

  it('confirms dirty edits before switching company routes and retains selection when declined', async () => {
    const confirmations = { confirm: vi.fn().mockResolvedValueOnce(false).mockResolvedValueOnce(true) };
    TestBed.configureTestingModule({
      providers: [
        provideRouter(routes), provideHttpClient(), provideHttpClientTesting(),
        { provide: AuthService, useValue: { isAuthenticated: () => true } },
        { provide: ConfirmationService, useValue: confirmations },
      ],
    });
    const service = TestBed.inject(CompanyService);
    const http = TestBed.inject(HttpTestingController);
    TestBed.tick();
    http.expectOne('/api/companies').flush([
      { id: 'c1', name: 'Acme', positions: [] },
      { id: 'c2', name: 'Other', positions: [] },
    ]);
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/companies/c1');
    harness.detectChanges();
    const form = harness.routeDebugElement!.query(By.directive(CompanyForm)).componentInstance as CompanyForm;
    form.form.controls.name.setValue('Unsaved');
    form.form.controls.name.markAsDirty();
    await harness.navigateByUrl('/companies/c2');
    harness.detectChanges();
    expect(service.selectedCompany()?.id).toBe('c1');
    expect(form.form.controls.name.value).toBe('Unsaved');
    await harness.navigateByUrl('/companies/c2');
    harness.detectChanges();
    expect(service.selectedCompany()?.id).toBe('c2');
    expect(form.form.controls.name.value).toBe('Other');
    http.match('/api/companies/c1/positions');
    http.match('/api/companies/c2/positions');
  });
});

describe('CompanyArea automatic interview loading', () => {
  it('loads interviews for the automatically selected position', async () => {
    await TestBed.configureTestingModule({
      imports: [CompanyArea],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    const http = TestBed.inject(HttpTestingController);
    TestBed.inject(CompanyService).selectCompany({ id: 'c1', name: 'Acme' });
    const fixture = TestBed.createComponent(CompanyArea);
    fixture.detectChanges();
    http.expectOne('/api/companies').flush([]);
    http.expectOne('/api/companies/c1/positions').flush([
      { id: 'p1', companyId: 'c1', title: 'Engineer', applyDate: null, status: 0 },
    ]);

    let interviewRequests = http.match('/api/positions/p1/interviews');
    for (let attempt = 0; attempt < 20 && !interviewRequests.length; attempt++) {
      fixture.detectChanges();
      await new Promise(resolve => setTimeout(resolve, 0));
      interviewRequests = http.match('/api/positions/p1/interviews');
    }
    expect(interviewRequests).toHaveLength(1);
    interviewRequests[0].flush([]);
    await fixture.whenStable();
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('app-interview-area')).not.toBeNull();
    expect(fixture.componentInstance.selectedPosition()?.id).toBe('p1');
  });
});
