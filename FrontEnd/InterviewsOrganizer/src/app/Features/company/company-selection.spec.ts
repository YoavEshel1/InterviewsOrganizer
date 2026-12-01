import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { Router, provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { vi } from 'vitest';
import { routes } from '../../app.routes';
import { AuthService } from '../../core/auth/auth.service';
import { ConfirmationService } from '../../shared/confirmation-dialog/confirmation.service';
import { CompanyForm } from './company-form/company-form';
import { CompanyService } from './companyService';

describe('Company selection routing', () => {
  const confirmations = { confirm: vi.fn() };
  const companies = [{ id: 'c1', name: 'Acme' }, { id: 'c2', name: 'Other' }];
  let http: HttpTestingController;
  let service: CompanyService;
  let router: Router;

  beforeEach(() => {
    confirmations.confirm.mockReset();
    TestBed.configureTestingModule({
      providers: [
        provideRouter(routes), provideHttpClient(), provideHttpClientTesting(),
        { provide: AuthService, useValue: { isAuthenticated: () => true } },
        { provide: ConfirmationService, useValue: confirmations },
      ],
    });
    http = TestBed.inject(HttpTestingController);
    service = TestBed.inject(CompanyService);
    router = TestBed.inject(Router);
  });

  async function settle(harness: RouterTestingHarness): Promise<void> {
    for (let i = 0; i < 5; i++) {
      TestBed.tick();
      await new Promise(resolve => setTimeout(resolve, 0));
    }
    harness.detectChanges();
  }

  async function open(path: string, initialCompanies = companies): Promise<RouterTestingHarness> {
    TestBed.tick();
    http.expectOne('/api/companies').flush(initialCompanies);
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl(path);
    await settle(harness);
    return harness;
  }

  function flushPositions(): void {
    http.match(request => request.method === 'GET' && request.url.endsWith('/positions'))
      .forEach(request => request.flush([]));
  }

  it('selects the first company and opens its details from the companies page', async () => {
    const harness = await open('/companies');
    expect(router.url).toBe('/companies/c1');
    expect(service.selectedCompany()?.id).toBe('c1');
    expect(harness.routeNativeElement?.querySelector('app-company-item .selected')?.textContent).toContain('Acme');
    const form = harness.routeDebugElement!.query(By.directive(CompanyForm)).componentInstance as CompanyForm;
    expect(form.form.controls.name.value).toBe('Acme');
    flushPositions();
  });

  it('respects deep links and keeps an unknown company URL without a selection', async () => {
    const harness = await open('/companies/c2');
    expect(service.selectedCompany()?.id).toBe('c2');
    await harness.navigateByUrl('/companies/missing');
    await settle(harness);
    expect(router.url).toBe('/companies/missing');
    expect(service.selectedCompany()).toBeNull();
    expect(harness.routeNativeElement?.querySelector('app-company-item .selected')).toBeNull();
    flushPositions();
  });

  it('restores a cleared selection from the explicit route instead of the first row', async () => {
    const harness = await open('/companies/c2');
    service.clearSelection();
    await settle(harness);
    expect(router.url).toBe('/companies/c2');
    expect(service.selectedCompany()?.id).toBe('c2');
    flushPositions();
  });

  it('does not select while creating and selects the first company after cancelling', async () => {
    const harness = await open('/companies');
    flushPositions();
    service.startCreatingCompany();
    await settle(harness);
    expect(router.url).toBe('/companies');
    expect(service.selectedCompany()).toBeNull();
    expect(service.isCreatingCompany()).toBe(true);
    const form = harness.routeDebugElement!.query(By.directive(CompanyForm)).componentInstance as CompanyForm;
    await form.cancel();
    await settle(harness);
    expect(router.url).toBe('/companies/c1');
    expect(service.selectedCompany()?.id).toBe('c1');
    flushPositions();
  });

  it('uses the current displayed order when choosing a default', async () => {
    const harness = await open('/companies');
    flushPositions();
    service.startCreatingCompany();
    await settle(harness);
    service.companiesResource.value.set([companies[1], companies[0]]);
    const form = harness.routeDebugElement!.query(By.directive(CompanyForm)).componentInstance as CompanyForm;
    await form.cancel();
    await settle(harness);
    expect(router.url).toBe('/companies/c2');
    expect(service.selectedCompany()?.id).toBe('c2');
    flushPositions();
  });

  it('restores the routed company after a successful edit and reload', async () => {
    const harness = await open('/companies/c2');
    flushPositions();
    const form = harness.routeDebugElement!.query(By.directive(CompanyForm)).componentInstance as CompanyForm;
    form.form.controls.name.setValue('Updated');
    form.form.controls.name.markAsDirty();
    const save = form.saveChanges();
    http.expectOne({ method: 'PUT', url: '/api/companies' }).flush({ id: 'c2', name: 'Updated' });
    await save;
    TestBed.tick();
    http.expectOne('/api/companies').flush([companies[0], { id: 'c2', name: 'Updated' }]);
    await settle(harness);
    expect(router.url).toBe('/companies/c2');
    expect(service.selectedCompany()?.name).toBe('Updated');
    expect(form.form.controls.name.value).toBe('Updated');
    flushPositions();
  });

  it('does not select or navigate when the company list is empty', async () => {
    const harness = await open('/companies', []);
    expect(router.url).toBe('/companies');
    expect(service.selectedCompany()).toBeNull();
    expect(harness.routeNativeElement?.querySelector('app-start-page')).not.toBeNull();
  });

  it('waits for loading, reports errors and selects after retry succeeds', async () => {
    TestBed.tick();
    const request = http.expectOne('/api/companies');
    const harness = await RouterTestingHarness.create();
    await harness.navigateByUrl('/companies');
    await settle(harness);
    expect(router.url).toBe('/companies');
    expect(service.selectedCompany()).toBeNull();
    request.flush('Failed', { status: 500, statusText: 'Error' });
    await settle(harness);
    expect(router.url).toBe('/companies');
    expect(harness.routeNativeElement?.textContent).toContain('Could not load companies');
    const buttons = Array.from(harness.routeNativeElement!.querySelectorAll('button'));
    buttons.find(button => button.textContent?.includes('Try again'))!.click();
    TestBed.tick();
    http.expectOne('/api/companies').flush(companies);
    await settle(harness);
    expect(router.url).toBe('/companies/c1');
    expect(service.selectedCompany()?.id).toBe('c1');
    flushPositions();
  });

  it('selects after saving a new company and the refreshed list loads', async () => {
    const harness = await open('/companies');
    flushPositions();
    service.startCreatingCompany();
    await settle(harness);
    const form = harness.routeDebugElement!.query(By.directive(CompanyForm)).componentInstance as CompanyForm;
    form.form.controls.name.setValue('New');
    form.form.controls.name.markAsDirty();
    const save = form.saveChanges();
    http.expectOne({ method: 'POST', url: '/api/companies' }).flush({ id: 'c3', name: 'New' });
    await save;
    TestBed.tick();
    http.expectOne('/api/companies').flush([...companies, { id: 'c3', name: 'New' }]);
    await settle(harness);
    expect(router.url).toBe('/companies/c1');
    expect(service.selectedCompany()?.id).toBe('c1');
    expect(confirmations.confirm).not.toHaveBeenCalled();
    flushPositions();
  });

  it('keeps dirty selection when navigation is declined and updates it when accepted', async () => {
    const harness = await open('/companies/c1');
    flushPositions();
    const form = harness.routeDebugElement!.query(By.directive(CompanyForm)).componentInstance as CompanyForm;
    form.form.controls.name.setValue('Unsaved');
    form.form.controls.name.markAsDirty();
    confirmations.confirm.mockResolvedValueOnce(false).mockResolvedValueOnce(true);
    await harness.navigateByUrl('/companies/c2');
    await settle(harness);
    expect(router.url).toBe('/companies/c1');
    expect(service.selectedCompany()?.id).toBe('c1');
    expect(form.form.controls.name.value).toBe('Unsaved');
    await harness.navigateByUrl('/companies/c2');
    await settle(harness);
    expect(service.selectedCompany()?.id).toBe('c2');
    expect(form.form.controls.name.value).toBe('Other');
    flushPositions();
  });

  it('does not replace the selection while a guarded navigation is pending', async () => {
    const harness = await open('/companies/c1');
    flushPositions();
    const form = harness.routeDebugElement!.query(By.directive(CompanyForm)).componentInstance as CompanyForm;
    form.form.controls.name.setValue('Unsaved');
    form.form.controls.name.markAsDirty();
    let decide!: (confirmed: boolean) => void;
    confirmations.confirm.mockReturnValue(new Promise<boolean>(resolve => { decide = resolve; }));
    const navigation = router.navigateByUrl('/companies/c2');
    await settle(harness);
    expect(service.selectedCompany()?.id).toBe('c1');
    expect(form.form.controls.name.value).toBe('Unsaved');
    decide(true);
    await navigation;
    await settle(harness);
    expect(router.url).toBe('/companies/c2');
    expect(service.selectedCompany()?.id).toBe('c2');
    flushPositions();
  });
});
