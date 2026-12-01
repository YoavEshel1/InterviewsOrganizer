import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { CompanyList } from "../../Features/company/company-list/company-list";
import { CompanyArea } from '../../Features/company/company-area/company-area';
import { CompanyService } from '../../Features/company/companyService';
import { StartPage } from '../../Features/start-page/start-page';
import { RouterOutlet } from '@angular/router';
import { PositionService } from '../../Features/position/position.service';
import { CompanySelectionService } from '../../Features/company/company-selection.service';

@Component({
  selector: 'app-main-area',
  changeDetection: ChangeDetectionStrategy.OnPush,
  imports: [CompanyList, CompanyArea, RouterOutlet, StartPage],
  providers: [PositionService, CompanySelectionService],// one instance of each service for this component and its children
  templateUrl: './main-area.html',
  styleUrl: './main-area.scss',
})
export class MainArea {
  private readonly companyService = inject(CompanyService);
  private readonly companySelection = inject(CompanySelectionService);

  protected readonly showStartPage = this.companyService.showStartPage;
  protected readonly isCreatingCompany = this.companyService.isCreatingCompany;
}
