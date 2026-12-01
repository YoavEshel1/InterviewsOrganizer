import { DestroyRef, inject, Injectable } from '@angular/core';
import { ConfirmationService } from './confirmation-dialog/confirmation.service';

interface WorkspaceChanges {
  isDirty: () => boolean;
  discard: () => void;
  isBusy?: () => boolean;
}
// Service to manage workspace changes and prompt the user 
// before discarding unsaved changes.

@Injectable({ providedIn: 'root' })
export class WorkspaceChangesService {
  private readonly confirmations = inject(ConfirmationService);
  private readonly entries = new Set<WorkspaceChanges>();
  private confirmation: Promise<boolean> | null = null;

  constructor() {
    if (typeof window !== 'undefined') {
      window.addEventListener('beforeunload', this.beforeUnload);
      inject(DestroyRef).onDestroy(() => window.removeEventListener('beforeunload', this.beforeUnload));
    }
  }

  register(entry: WorkspaceChanges, destroyRef: DestroyRef): void {
    this.entries.add(entry);
    destroyRef.onDestroy(() => this.entries.delete(entry));
  }

  hasPendingWrites(): boolean {
    return [...this.entries].some((entry) => entry.isBusy?.());
  }

  hasChangesExcept(excluded: WorkspaceChanges): boolean {
    return [...this.entries].some((entry) => entry !== excluded && entry.isDirty());
  }

  async confirmDiscard(excluded?: WorkspaceChanges): Promise<boolean> {
    if (this.hasPendingWrites()) {
      await this.confirmations.confirm({
        title: 'Please wait',
        message: 'A save or delete is in progress. Please wait for it to finish.',
        confirmLabel: 'OK',
      });
      return false;
    }
    const dirty = [...this.entries].filter((entry) => entry !== excluded && entry.isDirty());
    if (!dirty.length) {
      return true;
    }
    if (!this.confirmation) {
      this.confirmation = this.confirmations.confirm({
        title: 'Discard unsaved changes?',
        message: 'Your unsaved changes will be lost.',
        confirmLabel: 'Discard',
      });
    }
    try {
      const confirmed = await this.confirmation;
      if (confirmed) {
        dirty.forEach((entry) => entry.discard());
      }
      return confirmed;
    } finally {
      this.confirmation = null;
    }
  }

  private readonly beforeUnload = (event: BeforeUnloadEvent): void => {
    if ([...this.entries].some((entry) => entry.isDirty())) {
      event.preventDefault();
      event.returnValue = '';
    }
  };
}
