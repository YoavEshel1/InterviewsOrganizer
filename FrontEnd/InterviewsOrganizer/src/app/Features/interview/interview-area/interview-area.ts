import { ChangeDetectionStrategy, Component, DestroyRef, effect, inject, input, signal, untracked, viewChild } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { finalize, map, Observable } from 'rxjs';
import { getServerErrorMessage } from '../../../core/auth/server-error';
import { ConfirmationService } from '../../../shared/confirmation-dialog/confirmation.service';
import { WorkspaceChangesService } from '../../../shared/workspace-changes.service';
import { Interview } from '../../models/interview';
import { InterviewList, InterviewSave } from '../interview-list/interview-list';
import { InterviewService } from '../interview.service';

@Component({
  selector: 'app-interview-area',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [MatButtonModule, InterviewList],
  templateUrl: './interview-area.html',
  styleUrl: './interview-area.scss',
})
export class InterviewArea {
  readonly positionId = input.required<string>();
  private readonly service = inject(InterviewService);
  private readonly confirmations = inject(ConfirmationService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly changes = inject(WorkspaceChangesService);
  private readonly refreshToken = signal(0);
  private readonly list = viewChild(InterviewList);
  protected readonly resource = this.service.getInterviewsByPosition(this.positionId, this.refreshToken);
  protected readonly interviews = signal<Interview[]>([]);
  protected readonly hasDraft = signal(false);
  protected readonly expandedIds = signal<ReadonlySet<string>>(new Set());
  protected readonly busy = signal(false);
  protected readonly errorMessage = signal('');

  constructor() {
    this.changes.register({
      isDirty: () => this.hasDraft() || this.busy(),
      isBusy: () => this.busy(),
      discard: () => this.hasDraft.set(false),
    }, this.destroyRef);
    effect(() => {
      this.positionId();
      untracked(() => {
        this.interviews.set([]);
        this.hasDraft.set(false);
        this.expandedIds.set(new Set());
        this.errorMessage.set('');
      });
    });
    effect(() => {
      if (this.resource.hasValue() && !this.resource.isLoading()) {
        this.interviews.set(this.resource.value());
      }
    });
  }

  protected add(): void {
    this.hasDraft.set(true);
    this.setExpanded('draft', true);
  }

  protected setExpanded(id: string, expanded: boolean): void {
    this.expandedIds.update((previous) => {
      const next = new Set(previous);
      if (expanded) next.add(id); else next.delete(id);
      return next;
    });
  }

  protected save(request: InterviewSave): void {
    if (this.busy()) return;
    if (this.changes.hasPendingWrites()) {
      this.errorMessage.set('Please wait for the current save or delete to finish.');
      return;
    }
    const positionId = this.positionId();
    this.busy.set(true);
    this.errorMessage.set('');
    const operation: Observable<Interview | null> = request.id
      ? this.service.updateInterview(positionId, request.id, request.values).pipe(map(() => null))
      : this.service.createInterview(positionId, request.values);
    operation.pipe(finalize(() => this.busy.set(false)), takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (result) => {
        if (this.positionId() !== positionId) return;
        if (request.id) {
          this.list()?.markSaved(request.id);
        } else if (result?.id) {
          this.hasDraft.set(false);
          this.setExpanded('draft', false);
          this.setExpanded(result.id, true);
        } else {
          this.errorMessage.set('The server returned an interview without an ID.');
          return;
        }
        this.reload();
      },
      error: (error) => this.errorMessage.set(getServerErrorMessage(error, 'Could not save the interview. Please try again.')),
    });
  }

  //since we are using the confirmation service, 
  // we need to await the user's response before
  //  proceeding with the delete operation.
  protected async delete(id: string | null): Promise<void> {
    if (this.busy()) return;
    if (this.changes.hasPendingWrites()) {
      this.errorMessage.set('Please wait for the current save or delete to finish.');
      return;
    }
    const positionId = this.positionId();
    const confirmed = await this.confirmations.confirm({
      title: id ? 'Delete interview?' : 'Discard interview draft?',
      message: id ? 'This interview will be permanently deleted.' : 'This draft will be discarded.',
      confirmLabel: id ? 'Delete' : 'Discard',
    });
    if (!confirmed || this.positionId() !== positionId) return;
    if (!id) {
      this.hasDraft.set(false);
      this.setExpanded('draft', false);
      return;
    }
    this.busy.set(true);
    this.errorMessage.set('');
    this.service.deleteInterview(positionId, id)
      .pipe(finalize(() => this.busy.set(false)), takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          if (this.positionId() !== positionId) return;
          this.interviews.update((items) => items.filter((interview) => interview.id !== id));
          this.setExpanded(id, false);
          this.reload();
        },
        error: (error) => this.errorMessage.set(getServerErrorMessage(error, 'Could not delete the interview. Please try again.')),
      });
  }

  protected reload(): void {
    this.refreshToken.update((version) => version + 1);
  }
}
