import { HttpClient, httpResource } from '@angular/common/http';
import { DestroyRef, inject, Injectable, Injector, runInInjectionContext, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';
import { Position, PositionStatus } from '../models/position';

export interface CreatePositionRequest {
  title: string;
  applyDate: string | null;
  status: PositionStatus;
  notes: string;
}

@Injectable({ providedIn: 'root' })
export class PositionService {
  private readonly http = inject(HttpClient);
  private readonly injector = inject(Injector);
  private readonly destroyRef = inject(DestroyRef);

  private readonly positionsUrl = '/api/companies';
  private readonly resources = new Map<string, {
    refresh: () => void;
    resource: ReturnType<PositionService['createResource']>;
  }>();

  constructor() {
    this.destroyRef.onDestroy(() => {
      for (const entry of this.resources.values()) entry.resource.destroy();
    });
  }

  private createResource(companyId: string, version: ReturnType<typeof signal<number>>) {
    return httpResource<Position[]>(() => {
      version();
      return { url: `${this.positionsUrl}/${encodeURIComponent(companyId)}/positions` };
    }, { defaultValue: [] });
  }

  getPositions(companyId: string) {
    let entry = this.resources.get(companyId);
    if (!entry) {
      const version = signal(0);
      const resource = runInInjectionContext(this.injector, () => this.createResource(companyId, version));
      entry = { resource, refresh: () => version.update(value => value + 1) };
      this.resources.set(companyId, entry);
    }
    return entry.resource;
  }

  refresh(companyId: string): void {
    this.resources.get(companyId)?.refresh();
  }

  create(companyId: string, request: CreatePositionRequest): Observable<Position> {
    return this.http.post<Position>(
      `${this.positionsUrl}/${encodeURIComponent(companyId)}/positions`,
      request,
    ).pipe(tap(() => this.refresh(companyId)));
  }

  update(companyId: string, id: string, request: CreatePositionRequest): Observable<CreatePositionRequest> {
    return this.http.put<CreatePositionRequest>(
      `${this.positionsUrl}/${encodeURIComponent(companyId)}/positions/${encodeURIComponent(id)}`, request,
    ).pipe(tap(() => this.refresh(companyId)));
  }

  delete(companyId: string, id: string): Observable<void> {
    return this.http.delete<void>(`${this.positionsUrl}/${encodeURIComponent(companyId)}/positions/${encodeURIComponent(id)}`)
      .pipe(tap(() => this.refresh(companyId)));
  }
}
