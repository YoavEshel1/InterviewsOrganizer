import { computed, effect, inject, Injectable, signal, untracked } from '@angular/core';
import { CompanyService } from '../company/companyService';
import { Position } from '../models/position';
import { PositionService } from './position.service';

@Injectable()
export class PositionSelectionService {
  private readonly companies = inject(CompanyService);
  private readonly positions = inject(PositionService);
  private readonly selected = signal<Position | null>(null);
  private readonly creating = signal(false);
  private readonly inlineCreating = signal(false);
  private readonly columnClosed = signal(false);
  private readonly deletedId = signal<string | null>(null);
  private readonly companyFormOpen = signal(false);

  readonly selectedPosition = this.selected.asReadonly();
  readonly isCreatingPosition = this.creating.asReadonly();
  readonly mobileStep = signal<'positions' | 'interviews'>('positions');
  readonly isRightColumnOpen = computed(
    () => this.creating() || (this.selected() !== null && !this.columnClosed()),
  );

  constructor() {
    let previousCompanyId: string | null | undefined;
    effect(() => {
      const companyId = this.companies.selectedCompany()?.id ?? null;
      if (companyId === previousCompanyId) return;
      previousCompanyId = companyId;
      untracked(() => this.reset());
    });

    effect(() => this.selectDefault());
  }

  setCompanyFormOpen(open: boolean): void {
    this.companyFormOpen.set(open);
  }

  setInlineCreating(creating: boolean): void {
    this.inlineCreating.set(creating);
  }

  startCreating(): void {
    this.selected.set(null);
    this.creating.set(true);
    this.columnClosed.set(false);
    this.mobileStep.set('interviews');
  }

  select(position: Position): void {
    this.creating.set(false);
    this.selected.set(position);
    this.columnClosed.set(false);
    this.mobileStep.set('interviews');
  }

  save(position: Position): void {
    this.creating.set(false);
    this.selected.set(position);
    this.columnClosed.set(false);
  }

  deleteSelected(): void {
    this.deletedId.set(this.selected()?.id ?? null);
    this.selected.set(null);
    this.mobileStep.set('positions');
  }

  close(): void {
    this.creating.set(false);
    this.columnClosed.set(true);
    this.mobileStep.set('positions');
  }

  private reset(): void {
    this.selected.set(null);
    this.creating.set(false);
    this.inlineCreating.set(false);
    this.columnClosed.set(false);
    this.deletedId.set(null);
    this.mobileStep.set('positions');
  }

  private selectDefault(): void {
    const companyId = this.companies.selectedCompany()?.id;
    if (!companyId || this.companies.isCreatingCompany() || this.companyFormOpen()
        || this.creating() || this.inlineCreating() || this.selected()) return;
    const resource = untracked(() => this.positions.getPositions(companyId));
    if (resource.isLoading() || resource.error() || !resource.hasValue()) return;
    const first = resource.value().find(position => position.id !== this.deletedId());
    if (first) {
      this.columnClosed.set(false);
      this.selected.set(first);
    }
  }
}
