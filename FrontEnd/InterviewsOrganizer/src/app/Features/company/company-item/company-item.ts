import { Component, computed, inject, input, untracked } from '@angular/core';
import { CdkDrag, CdkDragHandle } from '@angular/cdk/drag-drop';
import { Company } from '../../models/company';
import { CompanyService } from '../companyService';
import { Router } from '@angular/router';
import { PositionService } from '../../position/position.service';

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
  protected readonly positions = computed(() => {
    const companyId = this.company().id;
    return untracked(() => this.positionService.getPositions(companyId));
  });

  isSelected = computed(() => this.companyService.selectedCompany()?.id === this.company().id);

  selectCompany() {
    void this.router.navigate(['/companies', this.company().id]);
  }

  editCompany() {
    this.companyService.editCompany(this.company());
  }

  protected retryPositions(event: Event): void {
    event.stopPropagation();
    this.positionService.refresh(this.company().id);
  }
}
