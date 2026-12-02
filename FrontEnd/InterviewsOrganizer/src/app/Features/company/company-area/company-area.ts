import { Component, effect, inject, input } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { CompanyForm } from '../company-form/company-form';
import { PositionArea } from '../../position/position-area/position-area';
import { PositionForm } from '../../position/position-form/position-form';
import { Position } from '../../models/position';
import { CompanyService } from '../companyService';
import { InterviewArea } from '../../interview/interview-area/interview-area';
import { WorkspaceChangesService } from '../../../shared/workspace-changes.service';
import { PositionSelectionService } from '../../position/position-selection.service';
import { MobileNavigationService } from '../../../shared/mobile-navigation.service';
import { MatIconModule } from '@angular/material/icon';
import { MatButtonModule } from '@angular/material/button';

@Component({
  selector: 'app-company-area',
  providers: [PositionSelectionService],
  imports: [MatCardModule, MatIconModule, MatButtonModule,
    CompanyForm,
    PositionArea,
    PositionForm,
    InterviewArea,
  ],
  templateUrl: './company-area.html',
  styleUrl: './company-area.scss',
})
export class CompanyArea {
  private companyService = inject(CompanyService);
  private readonly changes = inject(WorkspaceChangesService);
  protected readonly positionSelection = inject(PositionSelectionService);
  protected readonly mobileNavigation = inject(MobileNavigationService);
  company = this.companyService.selectedCompany;
  readonly isCreatingCompany = input(false);

  readonly selectedPosition = this.positionSelection.selectedPosition;
  readonly isCreatingPosition = this.positionSelection.isCreatingPosition;
  readonly mobileStep = this.positionSelection.mobileStep;
  readonly isRightColumnOpen = this.positionSelection.isRightColumnOpen;

  constructor() {
    effect(() => this.positionSelection.setCompanyFormOpen(this.isCreatingCompany()));
  }

  /**
   * Opens the new-position view only after pending changes can be discarded.
   * Awaiting the confirmation avoids changing the view before the user decides.
   * Promise<void> signals completion without returning a value.
   */
  async onStartCreatePosition(): Promise<void> {
    if (!await this.changes.confirmDiscard()) return;
    this.positionSelection.startCreating();
  }

  /**
   * Selects another position only after pending changes can be discarded.
   * Awaiting the confirmation avoids changing the selection before the user decides.
   * Promise<void> signals completion without returning a value.
   */
  async onSelectPosition(position: Position): Promise<void> {
    const companyId = this.company()?.id;
    if (!await this.changes.confirmDiscard() || this.company()?.id !== companyId) return;
    this.positionSelection.select(position);
    this.mobileNavigation.step.set('interviews');
  }

  onPositionSaved(savedPosition: Position): void {
    this.positionSelection.save(savedPosition);
  }

  onPositionDeleted(): void {
    this.positionSelection.deleteSelected();
    this.mobileNavigation.step.set('positions');
  }

  /**
   * Closes the position view only after pending changes can be discarded.
   * Awaiting the confirmation avoids closing the view before the user decides.
   * Promise<void> signals completion without returning a value.
   */
  async closeRightColumn(): Promise<void> {
    if (!await this.changes.confirmDiscard()) return;
    this.positionSelection.close();
    this.mobileNavigation.step.set('positions');
  }

  async backToCompanies(): Promise<void> {
    if (!await this.changes.confirmDiscard()) return;
    if (this.isCreatingCompany()) this.companyService.stopCreatingCompany();
    this.mobileNavigation.step.set('companies');
  }
}
