import { InterviewFeeling } from '../models/interview';

export const INTERVIEW_FEELINGS: ReadonlyArray<{ value: InterviewFeeling; label: string; icon: string }> = [
  { value: 1, label: 'Awesome', icon: 'sentiment_very_satisfied' },
  { value: 2, label: 'Good', icon: 'sentiment_satisfied' },
  { value: 3, label: 'OK', icon: 'sentiment_neutral' },
  { value: 4, label: 'Bad', icon: 'sentiment_dissatisfied' },
  { value: 5, label: 'Disaster', icon: 'sentiment_very_dissatisfied' },
];
