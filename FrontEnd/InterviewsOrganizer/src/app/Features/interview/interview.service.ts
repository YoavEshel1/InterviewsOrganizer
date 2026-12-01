import { HttpClient, httpResource } from '@angular/common/http';
import { inject, Injectable, Signal } from '@angular/core';
import { Observable } from 'rxjs';
import { Interview, InterviewValues } from '../models/interview';

@Injectable({ providedIn: 'root' })
export class InterviewService {
  private readonly http = inject(HttpClient);

  private url(positionId: string): string {
    return `/api/positions/${encodeURIComponent(positionId)}/interviews`;
  }

  getInterviewsByPosition(positionId: Signal<string>, refreshToken: Signal<number>) {
    return httpResource<Interview[]>(() => {
      const id = positionId();
      refreshToken();
      return id ? { url: this.url(id) } : undefined;
    }, { defaultValue: [] });
  }

  createInterview(positionId: string, interview: InterviewValues): Observable<Interview> {
    return this.http.post<Interview>(this.url(positionId), interview);
  }

  updateInterview(positionId: string, id: string, interview: InterviewValues): Observable<InterviewValues> {
    return this.http.put<InterviewValues>(`${this.url(positionId)}/${encodeURIComponent(id)}`, interview);
  }

  deleteInterview(positionId: string, id: string): Observable<void> {
    return this.http.delete<void>(`${this.url(positionId)}/${encodeURIComponent(id)}`);
  }
}
