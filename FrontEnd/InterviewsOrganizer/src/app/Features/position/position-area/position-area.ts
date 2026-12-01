import { Component, computed, effect, inject, input, output, signal, untracked } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { Position } from '../../models/position';
import { PositionForm } from '../position-form/position-form';
import { PositionList } from '../position-list/position-list';
import { WorkspaceChangesService } from '../../../shared/workspace-changes.service';

@Component({
  selector: 'app-position-area',
  imports: [MatButtonModule, PositionForm, PositionList],
  templateUrl: './position-area.html',
  styleUrl: './position-area.scss',
})
export class PositionArea {
  readonly companyId = input.required<string>();
  readonly saved = output<Position>();
  readonly selectPosition = output<Position>();
  readonly creatingChange = output<boolean>();

  protected readonly canAddPosition = computed(() => !!this.companyId());
  protected readonly showPositionForm = signal(false);
  private readonly changes = inject(WorkspaceChangesService);
  readonly selectedPositionId = input.required<string | null>();

  constructor() {
    effect(() => {
      this.companyId();
      untracked(() => this.showPositionForm.set(false));
    });
  }

  protected addPosition(): void {
    if (this.canAddPosition()) {
      this.showPositionForm.set(true);
      this.creatingChange.emit(true);
    }
  }

  protected async cancelPosition(): Promise<void> {
    if (await this.changes.confirmDiscard()) {
      this.showPositionForm.set(false);
      this.creatingChange.emit(false);
    }
  }

  protected onPositionSaved(position: Position): void {
    this.showPositionForm.set(false);
    this.creatingChange.emit(false);
    this.saved.emit(position);
  }
}
