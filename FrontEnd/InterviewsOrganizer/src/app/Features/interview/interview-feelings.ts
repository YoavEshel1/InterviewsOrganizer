import { InterviewFeeling } from '../models/interview';

interface FeelingOption {
  value: InterviewFeeling;
  label: string;
  icon: string;
}

export const DEFAULT_INTERVIEW_FEELING: InterviewFeeling = 3;

const FEELINGS_BY_VALUE = {
  1: { value: 1, label: 'Awesome', icon: 'sentiment_very_satisfied' },
  2: { value: 2, label: 'Good', icon: 'sentiment_satisfied' },
  3: { value: 3, label: 'OK', icon: 'sentiment_neutral' },
  4: { value: 4, label: 'Bad', icon: 'sentiment_dissatisfied' },
  5: { value: 5, label: 'Disaster', icon: 'sentiment_very_dissatisfied' },
} satisfies Record<InterviewFeeling, FeelingOption>;

export const INTERVIEW_FEELINGS: ReadonlyArray<FeelingOption> = Object.values(FEELINGS_BY_VALUE);

export function normalizeInterviewFeeling(value: number | null | undefined): number {
  return value == null || value === 0 ? DEFAULT_INTERVIEW_FEELING : value;
}

export function getInterviewFeeling(value: number): FeelingOption | undefined {
  switch (value) {
    case 1:
    case 2:
    case 3:
    case 4:
    case 5:
      return FEELINGS_BY_VALUE[value];
    default:
      return undefined;
  }
}
