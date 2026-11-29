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

  it('updates the grid when the right column opens and closes', () => {
    const grid: HTMLElement = fixture.nativeElement.querySelector('.company-area-grid');
    expect(grid.classList.contains('has-right-column')).toBe(false);

    component.onStartCreatePosition();
    fixture.detectChanges();
    expect(grid.classList.contains('has-right-column')).toBe(true);

    component.closeRightColumn();
    fixture.detectChanges();
    expect(grid.classList.contains('has-right-column')).toBe(false);
  });
});

describe('CompanyArea routing', () => {
  it('renders existing companies in the area and keeps created positions in the cache', async () => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter(routes),
        provideHttpClient(),
        provideHttpClientTesting(),
        { provide: AuthService, useValue: { isAuthenticated: () => true } },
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

    const position = {
      id: 'p1', title: 'Engineer', companyId: 'c1', applyDate: '2026-11-26', status: 0 as const,
    };
    const positionArea = harness.routeDebugElement?.query(By.directive(PositionArea));
    expect(positionArea).toBeTruthy();
    (positionArea!.componentInstance as PositionArea).saved.emit(position);
    expect(service.selectedCompany()?.positions).toEqual([position]);
    http.match('/api/companies/c1/positions').forEach((request) => request.flush([]));
  });
});
