import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { By } from '@angular/platform-browser';
import { provideRouter } from '@angular/router';
import { vi } from 'vitest';
import { ConfirmationService } from '../../../shared/confirmation-dialog/confirmation.service';
import { PositionArea } from '../../position/position-area/position-area';
import { PositionService } from '../../position/position.service';
import { PositionForm } from '../../position/position-form/position-form';
import { CompanyService } from '../companyService';
import { CompanyArea } from './company-area';
import { InterviewService } from '../../interview/interview.service';

describe('CompanyArea default position selection', () => {
  const first = { id: 'p1', companyId: 'c1', title: 'Engineer', applyDate: null, status: 0 as const };
  const second = { id: 'p2', companyId: 'c1', title: 'Designer', applyDate: null, status: 0 as const };
  let fixture: ComponentFixture<CompanyArea>;
  let http: HttpTestingController;
  let companies: CompanyService;
  let positions: PositionService;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CompanyArea],
      providers: [
        provideRouter([]), provideHttpClient(), provideHttpClientTesting(),
        { provide: ConfirmationService, useValue: { confirm: vi.fn().mockResolvedValue(true) } },
        { provide: InterviewService, useValue: { getInterviewsByPosition: () => ({
          hasValue: () => true, isLoading: () => false, value: () => [], error: () => null,
        }) } },
      ],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
    companies = TestBed.inject(CompanyService);
    positions = TestBed.inject(PositionService);
    companies.selectCompany({ id: 'c1', name: 'Acme' });
    fixture = TestBed.createComponent(CompanyArea);
    fixture.detectChanges();
    http.expectOne('/api/companies').flush([]);
  });

  async function settle(): Promise<void> {
    await fixture.whenStable();
    fixture.detectChanges();
  }

  it('selects the first loaded position, highlights it, and opens its details without changing mobile step', async () => {
    expect(fixture.componentInstance.selectedPosition()).toBeNull();
    http.expectOne('/api/companies/c1/positions').flush([first, second]);
    await settle();
    expect(fixture.componentInstance.selectedPosition()?.id).toBe('p1');
    expect(fixture.nativeElement.querySelector('app-position-item.selected')?.textContent).toContain('Engineer');
    expect(fixture.nativeElement.querySelector('.right-column-card')).not.toBeNull();
    expect(fixture.componentInstance.mobileStep()).toBe('positions');
  });

  it('preserves a user selection across refresh and permits closing and reopening it', async () => {
    http.expectOne('/api/companies/c1/positions').flush([first, second]);
    await settle();
    await fixture.componentInstance.onSelectPosition(second);
    positions.refresh('c1');
    fixture.detectChanges();
    http.expectOne('/api/companies/c1/positions').flush([first, second]);
    await settle();
    expect(fixture.componentInstance.selectedPosition()?.id).toBe('p2');
    await fixture.componentInstance.closeRightColumn();
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('.right-column-card')).toBeNull();
    expect(fixture.componentInstance.selectedPosition()?.id).toBe('p2');
    await fixture.componentInstance.onSelectPosition(second);
    fixture.detectChanges();
    expect(fixture.nativeElement.querySelector('.right-column-card')).not.toBeNull();
    expect(fixture.componentInstance.mobileStep()).toBe('interviews');
  });

  it('waits for the inline creation form to close before selecting a late response', async () => {
    const area = fixture.debugElement.query(By.directive(PositionArea)).componentInstance as PositionArea;
    area['addPosition']();
    fixture.detectChanges();
    http.expectOne('/api/companies/c1/positions').flush([first]);
    await settle();
    expect(fixture.componentInstance.selectedPosition()).toBeNull();
    await area['cancelPosition']();
    await settle();
    expect(fixture.componentInstance.selectedPosition()?.id).toBe('p1');
  });

  it('keeps the selected position and unsaved form values when a switch is declined', async () => {
    http.expectOne('/api/companies/c1/positions').flush([first, second]);
    await settle();
    const form = fixture.debugElement.queryAll(By.directive(PositionForm))[0].componentInstance as PositionForm;
    form['form'].controls.title.setValue('Unsaved');
    form['form'].controls.title.markAsDirty();
    vi.mocked(TestBed.inject(ConfirmationService).confirm).mockResolvedValueOnce(false);
    await fixture.componentInstance.onSelectPosition(second);
    fixture.detectChanges();
    expect(fixture.componentInstance.selectedPosition()?.id).toBe('p1');
    expect(form['form'].controls.title.value).toBe('Unsaved');
  });

  it('does not select a position from an empty list', async () => {
    http.expectOne('/api/companies/c1/positions').flush([]);
    await settle();
    expect(fixture.componentInstance.selectedPosition()).toBeNull();
    expect(fixture.nativeElement.querySelector('.right-column-card')).toBeNull();
  });

  it('selects the next position after deletion and never reselects the deleted one', async () => {
    http.expectOne('/api/companies/c1/positions').flush([first, second]);
    await settle();
    positions.refresh('c1');
    fixture.componentInstance.onPositionDeleted();
    fixture.detectChanges();
    http.expectOne('/api/companies/c1/positions').flush([second]);
    await settle();
    expect(fixture.componentInstance.selectedPosition()?.id).toBe('p2');
  });

  it('does not select from a failed request and selects after retry', async () => {
    http.expectOne('/api/companies/c1/positions').flush('Error', { status: 500, statusText: 'Error' });
    await settle();
    expect(fixture.componentInstance.selectedPosition()).toBeNull();
    positions.refresh('c1');
    fixture.detectChanges();
    http.expectOne('/api/companies/c1/positions').flush([first]);
    await settle();
    expect(fixture.componentInstance.selectedPosition()?.id).toBe('p1');
  });

  it('resets selection and chooses the first position of a newly selected company', async () => {
    http.expectOne('/api/companies/c1/positions').flush([first]);
    await settle();
    companies.selectCompany({ id: 'c2', name: 'Other' });
    fixture.detectChanges();
    expect(fixture.componentInstance.selectedPosition()).toBeNull();
    http.expectOne('/api/companies/c2/positions').flush([{ ...second, companyId: 'c2' }]);
    await settle();
    expect(fixture.componentInstance.selectedPosition()?.id).toBe('p2');
  });
});
