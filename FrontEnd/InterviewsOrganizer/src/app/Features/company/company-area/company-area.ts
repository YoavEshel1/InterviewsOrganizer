import { Component, computed, effect, inject, input, signal, untracked } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { CompanyForm } from '../company-form/company-form';
import { PositionArea } from '../../position/position-area/position-area';
import { PositionForm } from '../../position/position-form/position-form';
import { Position } from '../../models/position';
import { CompanyService } from '../companyService';
import { InterviewArea } from '../../interview/interview-area/interview-area';
import { WorkspaceChangesService } from '../../../shared/workspace-changes.service';

@Component({
  selector: 'app-company-area',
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
  company = this.companyService.selectedCompany;
  readonly isCreatingCompany = input(false);

  // managing the right column state (editing or creating a position)
  readonly selectedPosition = signal<Position | null>(null);
  readonly isCreatingPosition = signal<boolean>(false);

  // mobile navigation state
  readonly mobileStep = signal<'positions' | 'interviews'>('positions');

  readonly isRightColumnOpen = computed(
    () => this.isCreatingPosition() || this.selectedPosition() !== null
  );

  constructor() {
    let companyId: string | null | undefined;
    effect(() => {
      const currentId = this.company()?.id ?? null;
      if (currentId === companyId) return;
      companyId = currentId;
      untracked(() => {
        this.selectedPosition.set(null);
        this.isCreatingPosition.set(false);
        this.mobileStep.set('positions');
      });
    });
  }

  /**
   * Opens the new-position view only after pending changes can be discarded.
   * Awaiting the confirmation avoids changing the view before the user decides.
   * Promise<void> signals completion without returning a value.
   */
  async onStartCreatePosition(): Promise<void> {
    if (!await this.changes.confirmDiscard()) return;
    this.selectedPosition.set(null);
    this.isCreatingPosition.set(true);
    this.mobileStep.set('interviews');
  }

  /**
   * Selects another position only after pending changes can be discarded.
   * Awaiting the confirmation avoids changing the selection before the user decides.
   * Promise<void> signals completion without returning a value.
   */
  async onSelectPosition(position: Position): Promise<void> {
    if (position.id === this.selectedPosition()?.id) return;
    if (!await this.changes.confirmDiscard()) return;
    this.isCreatingPosition.set(false);
    this.selectedPosition.set(position);
    this.mobileStep.set('interviews');
  }

  onPositionSaved(savedPosition: Position): void {
    this.isCreatingPosition.set(false);
    this.selectedPosition.set(savedPosition);
  }

  onPositionDeleted(): void {
    this.selectedPosition.set(null);
    this.mobileStep.set('positions');
  }

  /**
   * Closes the position view only after pending changes can be discarded.
   * Awaiting the confirmation avoids closing the view before the user decides.
   * Promise<void> signals completion without returning a value.
   */
  async closeRightColumn(): Promise<void> {
    if (!await this.changes.confirmDiscard()) return;
    this.isCreatingPosition.set(false);
    this.selectedPosition.set(null);
    this.mobileStep.set('positions');
  }
}
