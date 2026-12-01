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

@Component({
  selector: 'app-company-area',
  providers: [PositionSelectionService],
  imports: [MatCardModule,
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
    if (position.id === this.selectedPosition()?.id) {
      this.positionSelection.select(position);
      return;
    }
    const companyId = this.company()?.id;
    if (!await this.changes.confirmDiscard() || this.company()?.id !== companyId) return;
    this.positionSelection.select(position);
  }

  onPositionSaved(savedPosition: Position): void {
    this.positionSelection.save(savedPosition);
  }

  onPositionDeleted(): void {
    this.positionSelection.deleteSelected();
  }

  /**
   * Closes the position view only after pending changes can be discarded.
   * Awaiting the confirmation avoids closing the view before the user decides.
   * Promise<void> signals completion without returning a value.
   */
  async closeRightColumn(): Promise<void> {
    if (!await this.changes.confirmDiscard()) return;
    this.positionSelection.close();
  }
}
