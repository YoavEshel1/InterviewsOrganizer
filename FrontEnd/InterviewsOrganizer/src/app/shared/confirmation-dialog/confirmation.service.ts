import { inject, Injectable } from '@angular/core';
import { MatDialog } from '@angular/material/dialog';
import { firstValueFrom, map } from 'rxjs';
import { ConfirmationDialog, ConfirmationDialogData } from './confirmation-dialog';

@Injectable({ providedIn: 'root' })
export class ConfirmationService {
  private readonly dialog = inject(MatDialog);

  confirm(data: ConfirmationDialogData): Promise<boolean> {
    //firstValueFrom converts the observable returned by afterClosed() 
    // into a promise, allowing us to use async/await.
    return firstValueFrom(
      this.dialog.open(ConfirmationDialog, { data, width: 'min(92vw, 28rem)', maxWidth: 'min(92vw, 28rem)' })
      //afterClosed() returns an observable that emits when the dialog is closed.
        .afterClosed()
        // Map the result to a boolean indicating whether the user confirmed.
        .pipe(map((confirmed: boolean | undefined) => confirmed === true)),
    );
  }
}
