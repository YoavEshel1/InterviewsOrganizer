import { Injectable, signal } from '@angular/core';

@Injectable({ providedIn: 'root' })
export class MobileNavigationService {
  readonly step = signal<'companies' | 'positions' | 'interviews'>('companies');
}
