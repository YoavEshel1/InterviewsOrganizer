import { ChangeDetectionStrategy, Component, DestroyRef, effect, inject, input, output } from '@angular/core';
import { FormControl, NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { provideNativeDateAdapter } from '@angular/material/core';
import { MatDatepickerModule } from '@angular/material/datepicker';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatTooltipModule } from '@angular/material/tooltip';
import { localDateString, parseLocalDate } from '../../../shared/functions/time';
import { WorkspaceChangesService } from '../../../shared/workspace-changes.service';
import { Interview, InterviewFeeling, InterviewValues } from '../../models/interview';

const feelings: ReadonlyArray<{ value: InterviewFeeling; label: string; icon: string }> = [
  { value: 1, label: 'Awesome', icon: 'sentiment-very-satisfied' },
  { value: 2, label: 'Good', icon: 'sentiment-satisfied' },
  { value: 3, label: 'OK', icon: 'sentiment-neutral' },
  { value: 4, label: 'Bad', icon: 'sentiment-dissatisfied' },
  { value: 5, label: 'Disaster', icon: 'sentiment-very-dissatisfied' },
];

@Component({
  selector: 'app-interview-form',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [ReactiveFormsModule, MatButtonModule, MatDatepickerModule, MatFormFieldModule, MatIconModule, MatInputModule, MatTooltipModule],
  providers: [provideNativeDateAdapter()],
  templateUrl: './interview-form.html',
  styleUrl: './interview-form.scss',
})
export class InterviewForm {
  readonly interview = input.required<Interview | null>();
  readonly busy = input(false);
  readonly saved = output<InterviewValues>();
  readonly deleted = output<void>();
  protected readonly feelings = feelings;
  protected readonly form = inject(NonNullableFormBuilder).group({
    date: new FormControl<Date | null>(null, Validators.required),
    feeling: new FormControl<InterviewFeeling>(3, { nonNullable: true, validators: [Validators.required, Validators.min(1), Validators.max(5)] }),
    interviewer: ['', Validators.maxLength(200)],
    notes: ['', Validators.maxLength(2000)],
  });
  private readonly changes = inject(WorkspaceChangesService);
  private currentId: string | null | undefined;

  constructor() {
    this.changes.register({ isDirty: () => this.form.dirty, discard: () => this.reset() }, inject(DestroyRef));
    effect(() => {
      const interview = this.interview();
      const id = interview?.id ?? null;
      if (id !== this.currentId || !this.form.dirty) {
        this.currentId = id;
        this.reset();
      }
    });
    effect(() => {
      if (this.busy()) this.form.disable({ emitEvent: false });
      else this.form.enable({ emitEvent: false });
    });
  }

  private reset(): void {
    const interview = this.interview();
    this.form.reset({
      date: interview ? parseLocalDate(interview.date) : new Date(),
      feeling: interview?.feeling ?? 3,
      interviewer: interview?.interviewer ?? '',
      notes: interview?.notes ?? '',
    });
  }

  markSaved(): void {
    this.form.markAsPristine();
    this.form.markAsUntouched();
  }

  protected selectFeeling(value: InterviewFeeling): void {
    this.form.controls.feeling.setValue(value);
    this.form.controls.feeling.markAsDirty();
  }

  protected save(): void {
    if (this.busy()) return;
    if (this.form.invalid || !this.form.controls.date.value) {
      this.form.markAllAsTouched();
      return;
    }
    const { date, feeling, interviewer, notes } = this.form.getRawValue();
    if (!date) return;
    this.saved.emit({ date: localDateString(date), feeling, interviewer: interviewer.trim() || null, notes: notes.trim() || null });
  }
}
