import { ChangeDetectionStrategy, Component, DestroyRef, effect, inject, input, output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule, MatIconRegistry } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatSelectModule } from '@angular/material/select';
import { MatExpansionModule } from '@angular/material/expansion';
import { DomSanitizer } from '@angular/platform-browser';
import { finalize, map, Observable } from 'rxjs';
import { getServerErrorMessage } from '../../../core/auth/server-error';
import { Position, POSITION_STATUS, POSITION_STATUS_OPTIONS, PositionStatus, positionStatusLabel } from '../../models/position';
import { START_PAGE_ICONS } from '../../start-page/start-page-icons';
import { PositionService } from '../position.service';
import { WorkspaceChangesService } from '../../../shared/workspace-changes.service';
import { ConfirmationService } from '../../../shared/confirmation-dialog/confirmation.service';

/** Local yyyy-MM-dd, so the chosen day is not shifted by the timezone. */
function toDateOnly(date: Date): string {
  const month = String(date.getMonth() + 1).padStart(2, '0');
  const day = String(date.getDate()).padStart(2, '0');
  return `${date.getFullYear()}-${month}-${day}`;
}

@Component({
  selector: 'app-position-form',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [
    ReactiveFormsModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
    MatDatepickerModule,
    MatButtonModule,
    MatCardModule,
    MatIconModule,
    MatProgressSpinnerModule,
    MatExpansionModule,
  ],
  providers: [provideNativeDateAdapter()],
  templateUrl: './position-form.html',
  styleUrl: './position-form.scss',
})
export class PositionForm {
  private readonly positionService = inject(PositionService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly changes = inject(WorkspaceChangesService);

  readonly companyId = input.required<string>();
  readonly position = input.required<Position | null>();
  readonly saved = output<Position>();
  readonly cancelled = output<void>();
  readonly deleted = output<Position>();

  protected readonly statusOptions = POSITION_STATUS_OPTIONS;
  protected readonly statusLabel = positionStatusLabel;
  protected readonly expanded = signal(false);
  protected readonly saving = signal(false);
  protected readonly errorMessage = signal('');

  protected readonly form = inject(NonNullableFormBuilder).group({
    title: ['', [Validators.required, Validators.maxLength(200)]],
    applyDate: new FormControl<Date | null>(null),
    status: [POSITION_STATUS.Applied as PositionStatus],
    notes: ['', Validators.maxLength(2000)],
  });

  constructor() {
    const registry = inject(MatIconRegistry);
    const sanitizer = inject(DomSanitizer);
    for (const [name, markup] of Object.entries(START_PAGE_ICONS)) {
      registry.addSvgIconLiteral(name, sanitizer.bypassSecurityTrustHtml(markup));
    }
    this.changes.register({
      isDirty: () => this.form.dirty || this.saving(),
      isBusy: () => this.saving(),
      discard: () => this.resetForm(),
    }, this.destroyRef);
    effect(() => {
      const position = this.position();
      this.expanded.set(!position);
      if (!this.form.dirty) this.resetForm(position);
    });
    effect(() => {
      if (this.saving()) this.form.disable({ emitEvent: false });
      else this.form.enable({ emitEvent: false });
    });
  }

  private readonly confirmations = inject(ConfirmationService);

  private resetForm(position = this.position()): void {
    const date = position?.applyDate;
    const match = date && /^(\d{4})-(\d{2})-(\d{2})/.exec(date);
    this.form.reset({
      title: position?.title ?? '',
      applyDate: match ? new Date(Number(match[1]), Number(match[2]) - 1, Number(match[3])) : null,
      status: position?.status ?? POSITION_STATUS.Applied,
      notes: position?.notes ?? '',
    });
  }

  protected onSubmit(): void {
    if (this.saving()) {
      return;
    }
    if (this.changes.hasPendingWrites()) {
      this.errorMessage.set('Please wait for the current save or delete to finish.');
      return;
    }
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      this.expanded.set(true);
      return;
    }

    const { title, applyDate, status, notes } = this.form.getRawValue();
    this.errorMessage.set('');
    this.saving.set(true);

    const position = this.position();
    const request = { title: title.trim(), applyDate: applyDate ? toDateOnly(applyDate) : null, status, notes };
    const operation: Observable<Position> = position
      ? this.positionService.update(this.companyId(), position.id, request).pipe(map((response) => ({ ...position, ...response })))
      : this.positionService.create(this.companyId(), request);
    operation
      .pipe(
        finalize(() => this.saving.set(false)),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (saved) => {
          if (!saved.id) {
            this.errorMessage.set('The server returned a position without an ID.');
            return;
          }
          this.form.markAsPristine();
          this.saved.emit(saved);
          if (!position) this.resetForm(null);
        },
        error: (error) =>
          this.errorMessage.set(getServerErrorMessage(error, 'Could not save the position. Please try again.')),
      });
  }

  protected async deletePosition(): Promise<void> {
    const position = this.position();
    if (!position || this.saving()) return;
    if (this.changes.hasPendingWrites()) {
      this.errorMessage.set('Please wait for the current save or delete to finish.');
      return;
    }
    const confirmed = await this.confirmations.confirm({
      title: 'Delete position?',
      message: 'This position and its interviews will be permanently deleted. Unsaved changes in this position will be lost.',
      confirmLabel: 'Delete',
    });
    if (!confirmed || this.position()?.id !== position.id) return;
    this.errorMessage.set('');
    this.saving.set(true);
    this.positionService.delete(this.companyId(), position.id)
      .pipe(finalize(() => this.saving.set(false)), takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => { this.form.markAsPristine(); this.deleted.emit(position); },
        error: (error) => this.errorMessage.set(getServerErrorMessage(error, 'Could not delete the position. Please try again.')),
      });
  }
}
