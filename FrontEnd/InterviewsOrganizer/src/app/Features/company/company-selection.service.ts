import { effect, inject, Injectable } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router } from '@angular/router';
import { filter } from 'rxjs';
import { CompanyService } from './companyService';


// Service responsible for managing the selection of companies
//  and synchronizing it with the router state.

@Injectable()
export class CompanySelectionService {
  private readonly companies = inject(CompanyService);
  private readonly router = inject(Router);
  private readonly navigationEnd = toSignal(
    this.router.events.pipe(filter((event): event is NavigationEnd => event instanceof NavigationEnd)),
    { initialValue: null },
  );
  private automaticTarget: string | null = null;

  constructor() {
    effect(() => {
      if (this.companies.isCreatingCompany()) {
        void this.router.navigate(['/companies']).catch(error => {
          console.error('Could not open the new company form.', error);
        });
      }
    });

    effect(() => this.synchronizeSelection());
  }

  private synchronizeSelection(): void {
    this.navigationEnd();
    const navigating = this.router.currentNavigation() !== null;
    if (this.companies.isCreatingCompany()) {
      this.automaticTarget = null;
      return;
    }
    if (navigating || this.companies.loadingCompanies() || this.companies.companiesError()) return;

    const segments = this.router.parseUrl(this.router.url).root.children['primary']?.segments;
    if (!segments || segments[0]?.path !== 'companies') return;
    const companies = this.companies.companies();
    const selected = this.companies.selectedCompany();
    const routeId = segments[1]?.path;
    if (routeId) {
      this.automaticTarget = null;
      const matchingCompany = companies.find(company => company.id === routeId);
      if (matchingCompany && selected !== matchingCompany) this.companies.selectCompany(matchingCompany);
      else if (!matchingCompany && selected) this.companies.clearSelection();
      return;
    }

    const target = companies.find(company => company.id === selected?.id) ?? companies[0];
    if (!target || this.automaticTarget === target.id) return;
    this.automaticTarget = target.id;
    void this.router.navigate(['/companies', target.id]).catch(error => {
      console.error('Could not open the default company.', error);
    });
  }
}
