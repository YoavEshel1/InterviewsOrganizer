import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideRouter, Router } from '@angular/router';
import { vi } from 'vitest';
import { PositionService } from '../../position/position.service';

import { CompanyItem } from './company-item';

describe('CompanyItem', () => {
  let component: CompanyItem;
  let fixture: ComponentFixture<CompanyItem>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CompanyItem],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    })
    .compileComponents();

    fixture = TestBed.createComponent(CompanyItem);
    component = fixture.componentInstance;
    fixture.componentRef.setInput('company', { id: 'c1', name: 'Acme' });
    fixture.detectChanges();
    const http = TestBed.inject(HttpTestingController);
    http.expectOne('/api/companies').flush([]);
    http.expectOne('/api/companies/c1/positions').flush([]);
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('displays a failed position request and retries without selecting the company', async () => {
    const http = TestBed.inject(HttpTestingController);
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate');
    TestBed.inject(PositionService).refresh('c1');
    fixture.detectChanges();
    http.expectOne('/api/companies/c1/positions').flush('Failure', { status: 500, statusText: 'Error' });
    await fixture.whenStable();
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Could not load positions');

    fixture.nativeElement.querySelector('button').click();
    fixture.detectChanges();
    http.expectOne('/api/companies/c1/positions').flush([]);
    await fixture.whenStable();
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('No positions defined');
    expect(navigate).not.toHaveBeenCalled();
  });
});
