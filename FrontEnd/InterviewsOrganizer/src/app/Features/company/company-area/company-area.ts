import { Component, computed, inject, input, signal } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { CompanyForm } from '../company-form/company-form';
import { PositionArea } from '../../position/position-area/position-area';
import { PositionForm } from '../../position/position-form/position-form';
import { Position } from '../../models/position';
import { CompanyService } from '../companyService';
//import { InterviewList } from '../../interview/interview-list/interview-list';

@Component({
  selector: 'app-company-area',
  imports: [MatCardModule,
    CompanyForm,
    PositionArea,
    PositionForm,
    //InterviewList,
  ],
  templateUrl: './company-area.html',
  styleUrl: './company-area.scss',
})
export class CompanyArea {
  private companyService = inject(CompanyService);
  company = this.companyService.selectedCompany;
  readonly isCreatingCompany = input(false);

  // managing the right column state (editing or creating a position)
  readonly selectedPosition = signal<Position | null>(null);
  readonly isCreatingPosition = signal<boolean>(false);

  // mobile navigation state
  readonly mobileStep = signal<'positions' | 'interviews'>('positions');

  readonly isRightColumnOpen = computed(
    () => this.isCreatingPosition() || this.selectedPosition() !== null
  );

  onStartCreatePosition(): void {
    this.selectedPosition.set(null);
    this.isCreatingPosition.set(true);
    this.mobileStep.set('interviews');
  }

  onSelectPosition(position: Position): void {
    this.isCreatingPosition.set(false);
    this.selectedPosition.set(position);
    this.mobileStep.set('interviews');
  }

  onPositionSaved(savedPosition: Position): void {
    this.isCreatingPosition.set(false);
    this.selectedPosition.set(savedPosition);
  }

  onPositionCreated(position: Position, companyId: string): void {
    this.companyService.addPositionToCompany(position.companyId || companyId, position);
  }

  closeRightColumn(): void {
    this.isCreatingPosition.set(false);
    this.selectedPosition.set(null);
    this.mobileStep.set('positions');
  }
}
