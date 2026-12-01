import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { vi } from 'vitest';
import { DestroyRef } from '@angular/core';
import { ConfirmationService } from '../../../shared/confirmation-dialog/confirmation.service';
import { WorkspaceChangesService } from '../../../shared/workspace-changes.service';
import { CompanyService } from '../companyService';
import { CompanyForm } from './company-form';

describe('CompanyForm', () => {
  const confirmations = { confirm: vi.fn() };

  function setup() {
    TestBed.configureTestingModule({
      imports: [CompanyForm],
      providers: [
        provideRouter([]), provideHttpClient(), provideHttpClientTesting(),
        { provide: ConfirmationService, useValue: confirmations },
      ],
    });
    const service = TestBed.inject(CompanyService);
    const http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(CompanyForm);
    fixture.componentRef.setInput('company', null);
    fixture.componentRef.setInput('isCreating', true);
    fixture.detectChanges();
    return { fixture, service, http };
  }

  beforeEach(() => confirmations.confirm.mockReset());

  it('creates a company and marks the form pristine only after success', async () => {
    const { fixture, service, http } = setup();
    service.startCreatingCompany();
    TestBed.tick();
    fixture.componentInstance.form.patchValue({ name: 'Acme' });
    fixture.componentInstance.form.markAsDirty();
    const save = fixture.componentInstance.saveChanges();
    const request = http.expectOne({ method: 'POST', url: '/api/companies' });
    expect(request.request.body.name).toBe('Acme');
    expect(fixture.componentInstance.form.dirty).toBe(true);
    request.flush({ id: 'c1', name: 'Acme', positions: [] });
    await save;
    expect(fixture.componentInstance.form.pristine).toBe(true);
    http.match('/api/companies');
  });

  it('keeps form data and reports a failed save', async () => {
    const { fixture, http } = setup();
    fixture.componentInstance.form.patchValue({ name: 'Acme' });
    fixture.componentInstance.form.markAsDirty();
    const save = fixture.componentInstance.saveChanges();
    http.expectOne({ method: 'POST', url: '/api/companies' })
      .flush('Save failed', { status: 400, statusText: 'Bad Request' });
    await save;
    expect(fixture.componentInstance.form.controls.name.value).toBe('Acme');
    expect(fixture.componentInstance.form.dirty).toBe(true);
    expect(fixture.componentInstance.errorMessage()).toBe('Save failed');
    http.match('/api/companies');
  });

  it('keeps dirty values when cancel is declined and discards when accepted', async () => {
    const { fixture, service, http } = setup();
    service.startCreatingCompany();
    TestBed.tick();
    fixture.componentInstance.form.patchValue({ name: 'Acme' });
    fixture.componentInstance.form.markAsDirty();
    confirmations.confirm.mockResolvedValueOnce(false).mockResolvedValueOnce(true);
    await fixture.componentInstance.cancel();
    expect(fixture.componentInstance.form.controls.name.value).toBe('Acme');
    expect(service.isCreatingCompany()).toBe(true);
    await fixture.componentInstance.cancel();
    expect(fixture.componentInstance.form.controls.name.value).toBe('');
    expect(service.isCreatingCompany()).toBe(false);
    http.match('/api/companies');
  });

  it('confirms other unsaved workspace changes before saving a company', async () => {
    const { fixture, http } = setup();
    const changes = TestBed.inject(WorkspaceChangesService);
    const discard = vi.fn();
    changes.register({ isDirty: () => true, discard }, TestBed.inject(DestroyRef));
    fixture.componentInstance.form.patchValue({ name: 'Acme' });
    fixture.componentInstance.form.markAsDirty();
    confirmations.confirm.mockResolvedValueOnce(false).mockResolvedValueOnce(true);
    await fixture.componentInstance.saveChanges();
    http.expectNone((req) => req.method === 'POST');
    expect(fixture.componentInstance.form.controls.name.value).toBe('Acme');
    const save = fixture.componentInstance.saveChanges();
    await Promise.resolve();
    await Promise.resolve();
    expect(discard).toHaveBeenCalledOnce();
    http.expectOne({ method: 'POST', url: '/api/companies' }).flush({ id: 'c1', name: 'Acme', positions: [] });
    await save;
    http.match('/api/companies');
  });
});
