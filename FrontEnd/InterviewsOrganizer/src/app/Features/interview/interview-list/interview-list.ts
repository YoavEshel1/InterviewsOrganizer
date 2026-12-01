import { DatePipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, input, output, viewChildren } from '@angular/core';
import { MatExpansionModule } from '@angular/material/expansion';
import { Interview, InterviewValues } from '../../models/interview';
import { InterviewForm } from '../interview-form/interview-form';

export interface InterviewSave {
  id: string | null;
  values: InterviewValues;
}

@Component({
  selector: 'app-interview-list',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [DatePipe, MatExpansionModule, InterviewForm],
  templateUrl: './interview-list.html',
  styleUrl: './interview-list.scss',
})
export class InterviewList {
  readonly interviews = input.required<Interview[]>();
  readonly hasDraft = input(false);
  readonly expandedIds = input.required<ReadonlySet<string>>();
  readonly busy = input(false);
  readonly saved = output<InterviewSave>();
  readonly deleted = output<string | null>();
  readonly expandedChange = output<{ id: string; expanded: boolean }>();
  private readonly forms = viewChildren(InterviewForm);

  markSaved(id: string): void {
    this.forms().find((form) => form.interview()?.id === id)?.markSaved();
  }
}
