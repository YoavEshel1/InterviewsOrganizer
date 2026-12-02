import { Component, computed, effect, inject, input, signal, untracked } from '@angular/core';
import { CdkDrag, CdkDragHandle } from '@angular/cdk/drag-drop';
import { Company } from '../../models/company';
import { CompanyService } from '../companyService';
import { Router } from '@angular/router';
import { PositionService } from '../../position/position.service';
import { MobileNavigationService } from '../../../shared/mobile-navigation.service';

@Component({
  selector: 'app-company-item',
  imports: [CdkDrag, CdkDragHandle],
  templateUrl: './company-item.html',
  styleUrl: './company-item.scss',
})
export class CompanyItem {

  readonly company =input.required<Company>();
  private companyService = inject(CompanyService);
  private router = inject(Router);
  private readonly positionService = inject(PositionService);
  private readonly mobileNavigation = inject(MobileNavigationService);
  protected readonly logoFailed = signal(false);
  protected readonly initials = computed(() => this.company().name.trim().split(/\s+/).slice(0, 2).map(part => part[0]).join('').toUpperCase());
  constructor() {
    effect(() => {
      this.company().logoUrl;
      this.logoFailed.set(false);
    });
  }
  protected readonly positions = computed(() => {
    const companyId = this.company().id;
    return untracked(() => this.positionService.getPositions(companyId));
  });

  isSelected = computed(() => this.companyService.selectedCompany()?.id === this.company().id);

  async selectCompany(): Promise<void> {
    const companyId = this.company().id;
    if (this.router.url === this.router.serializeUrl(this.router.createUrlTree(['/companies', companyId]))
        || await this.router.navigate(['/companies', companyId])) {
      this.mobileNavigation.step.set('positions');
    }
  }

  editCompany() {
    this.companyService.editCompany(this.company());
  }

  protected retryPositions(event: Event): void {
    event.stopPropagation();
    this.positionService.refresh(this.company().id);
  }
}
