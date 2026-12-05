import { ChangeDetectionStrategy, Component, DestroyRef, effect, inject, input, output } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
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
import { DEFAULT_INTERVIEW_FEELING, getInterviewFeeling, INTERVIEW_FEELINGS, normalizeInterviewFeeling } from '../interview-feelings';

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
  protected readonly feelings = INTERVIEW_FEELINGS;
  protected readonly form = inject(NonNullableFormBuilder).group({
    date: new FormControl<Date | null>(null, Validators.required),
    feeling: new FormControl<number>(DEFAULT_INTERVIEW_FEELING, {
      nonNullable: true,
      validators: [(control) => getInterviewFeeling(control.value) ? null : { invalidFeeling: true }],
    }),
    interviewer: ['', Validators.maxLength(200)],
    notes: ['', Validators.maxLength(2000)],
  });
  readonly feeling = toSignal(this.form.controls.feeling.valueChanges, { initialValue: this.form.controls.feeling.value });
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
      feeling: normalizeInterviewFeeling(interview?.feeling),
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
    const option = getInterviewFeeling(feeling);
    if (!option) {
      this.form.controls.feeling.setErrors({ invalidFeeling: true });
      return;
    }
    this.saved.emit({ date: localDateString(date), feeling: option.value, interviewer: interviewer.trim() || null, notes: notes.trim() || null });
  }
}
