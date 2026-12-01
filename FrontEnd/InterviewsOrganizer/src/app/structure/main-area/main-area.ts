import { ChangeDetectionStrategy, Component, effect, inject } from '@angular/core';
import { CompanyList } from "../../Features/company/company-list/company-list";
import { CompanyArea } from '../../Features/company/company-area/company-area';
import { CompanyService } from '../../Features/company/companyService';
import { StartPage } from '../../Features/start-page/start-page';
import { Router, RouterOutlet } from '@angular/router';
import { PositionService } from '../../Features/position/position.service';

@Component({
  selector: 'app-main-area',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CompanyList, CompanyArea, RouterOutlet, StartPage],
  providers: [PositionService],// use the same instance throughout this component and its children
  templateUrl: './main-area.html',
  styleUrl: './main-area.scss',
})
export class MainArea {
  private readonly companyService = inject(CompanyService);
  private readonly router = inject(Router);

  protected readonly showStartPage = this.companyService.showStartPage;
  protected readonly isCreatingCompany = this.companyService.isCreatingCompany;

  constructor() {
    // Leave any /companies/:id child route so it cannot re-select a company over the blank form.
    effect(() => {
      if (this.isCreatingCompany()) {
        void this.router.navigate(['/companies']);
      }
    });
  }
}
