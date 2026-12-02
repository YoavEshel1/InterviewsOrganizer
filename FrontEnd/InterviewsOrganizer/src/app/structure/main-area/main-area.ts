import { ChangeDetectionStrategy, Component, effect, inject } from '@angular/core';
import { CompanyList } from "../../Features/company/company-list/company-list";
import { CompanyArea } from '../../Features/company/company-area/company-area';
import { CompanyService } from '../../Features/company/companyService';
import { StartPage } from '../../Features/start-page/start-page';
import { RouterOutlet } from '@angular/router';
import { PositionService } from '../../Features/position/position.service';
import { CompanySelectionService } from '../../Features/company/company-selection.service';
import { MobileNavigationService } from '../../shared/mobile-navigation.service';

@Component({
  selector: 'app-main-area',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CompanyList, CompanyArea, RouterOutlet, StartPage],
  providers: [PositionService, CompanySelectionService, MobileNavigationService],
  templateUrl: './main-area.html',
  styleUrl: './main-area.scss',
})
export class MainArea {
  private readonly companyService = inject(CompanyService);
  private readonly companySelection = inject(CompanySelectionService);
  protected readonly mobileNavigation = inject(MobileNavigationService);

  protected readonly showStartPage = this.companyService.showStartPage;
  protected readonly isCreatingCompany = this.companyService.isCreatingCompany;

  constructor() {
    effect(() => {
      if (this.isCreatingCompany()) this.mobileNavigation.step.set('positions');
    });
  }
}
