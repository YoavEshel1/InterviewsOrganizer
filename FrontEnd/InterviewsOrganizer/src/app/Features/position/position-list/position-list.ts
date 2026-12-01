import { Component, computed, inject, input, output, untracked } from '@angular/core';
import { PositionService } from '../position.service';
import { PositionItem } from '../position-item/position-item';
import { Position } from '../../models/position';

@Component({
  selector: 'app-position-list',
  imports: [PositionItem],
  templateUrl: './position-list.html',
  styleUrl: './position-list.scss',
})
export class PositionList {
  private readonly positionService = inject(PositionService);

  readonly companyId = input.required<string>();
  readonly selectedPositionId = input<string | null>(null);
  readonly positionSelected = output<Position>();
  readonly positions = computed(() => {
    const companyId = this.companyId();
    return untracked(() => this.positionService.getPositions(companyId));
  });

  protected selectPosition(positionId: string): void {
    const resource = this.positions();
    const position = resource.hasValue() ? resource.value().find((item) => item.id === positionId) : undefined;
    if (position) this.positionSelected.emit(position);
  }

  reload(): void {
    this.positionService.refresh(this.companyId());
  }
}
