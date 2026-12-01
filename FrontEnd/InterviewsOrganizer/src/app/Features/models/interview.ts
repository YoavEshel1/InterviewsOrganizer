export type InterviewFeeling = 1 | 2 | 3 | 4 | 5;

export interface Interview {
  id: string;
  date: string;
  feeling: InterviewFeeling;
  positionId: string;
  interviewer: string | null;
  notes?: string | null;
}

export interface InterviewValues {
  date: string;
  feeling: InterviewFeeling;
  interviewer: string | null;
  notes: string | null;
}
