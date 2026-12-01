import { Component, DestroyRef, effect, inject, input, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { finalize, firstValueFrom, map } from 'rxjs';
import { Company } from '../../models/company';
import { CompanyService } from '../companyService';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule, MatIconRegistry } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { DomSanitizer } from '@angular/platform-browser';
import { ActivatedRoute } from '@angular/router';
import { START_PAGE_ICONS } from '../../start-page/start-page-icons';
import { WorkspaceChangesService } from '../../../shared/workspace-changes.service';
import { getServerErrorMessage } from '../../../core/auth/server-error';

@Component({
  selector: 'app-company-form',
  imports: [
    ReactiveFormsModule,
    MatFormFieldModule,
    MatInputModule,
    MatButtonModule,
    MatCardModule,
    MatIconModule    
  ],
  templateUrl: './company-form.html',
  styleUrl: './company-form.scss',
})
export class CompanyForm {

  private companyService = inject(CompanyService);
  private fb = inject(FormBuilder);
  private route = inject(ActivatedRoute);
  private readonly routeCompanyId = toSignal(this.route.paramMap.pipe(map((params) => params.get('id'))), {
    initialValue: this.route.snapshot.paramMap.get('id'),
  });
  private readonly changes = inject(WorkspaceChangesService);
  private readonly destroyRef = inject(DestroyRef);
  readonly saving = signal(false);
  readonly errorMessage = signal('');
  private readonly changeEntry = {
    isDirty: () => this.form.dirty || this.saving(),
    isBusy: () => this.saving(),
    discard: () => this.restoreForm(),
  };

  readonly company = input.required<Company | null>();
  readonly isCreating = input.required<boolean>();

  // readonly isCreating = this.companyService.isCreatingCompany;
  // readonly company = this.companyService.selectedCompany;

  form = this.fb.group({
    name: ['', Validators.required],
    companyInfo: [''],
    logoUrl: [''],
  });



  constructor() {
    this.changes.register(this.changeEntry, this.destroyRef);
    effect(() => {
      if (this.saving()) this.form.disable({ emitEvent: false });
      else this.form.enable({ emitEvent: false });
    });
    const registry = inject(MatIconRegistry);
    const sanitizer = inject(DomSanitizer);
    for (const [name, markup] of Object.entries(START_PAGE_ICONS)) {
      registry.addSvgIconLiteral(name, sanitizer.bypassSecurityTrustHtml(markup));
    }
    effect(() => {
      const id = this.routeCompanyId();
      const company = this.companyService.companies().find(c => c.id === id);
      if (company) {
        this.companyService.editCompany(company);
      }
    });

    effect(() => {
      const selectedCompany = this.companyService.selectedCompany();
      if (selectedCompany && !this.form.dirty) {
        this.rebuildForm(selectedCompany);
      }
    });

    effect(() => {
      if (this.companyService.isCreatingCompany()) {
        this.resetForm();
      }
    });

  }

  private resetForm() {
    this.form.reset({ name: '', companyInfo: '', logoUrl: '' });
  }

  rebuildForm(selectedCompany: Company) {
    this.form.patchValue({
      name: selectedCompany.name,
      companyInfo: selectedCompany.companyInfo,
      logoUrl: selectedCompany.logoUrl
    });
  }

  /** Was a top-level field touched and is invalid? */
  isInvalid(field: string): boolean {
    const ctrl = this.form.get(field);
    return !!(ctrl?.invalid && ctrl.touched);
  }

  async saveChanges(): Promise<void> {
    if (this.saving()) return;
    if (this.changes.hasPendingWrites()) {
      this.errorMessage.set('Please wait for the current save or delete to finish.');
      return;
    }
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    if (this.changes.hasChangesExcept(this.changeEntry) 
      && !await this.changes.confirmDiscard(this.changeEntry)) 
    return;
    this.saving.set(true);
    this.errorMessage.set('');
    try {
      // Attempt to save the company using the company service. 
      // If successful, mark the form as pristine.
      //firstValueFrom converts the observable returned by save() 
      // into a promise, allowing us to use async/await.
      await firstValueFrom(
        this.companyService.save({
          id: this.companyService.selectedCompany()?.id,
          ...this.form.getRawValue(),
        } as Company)
      );
      this.form.markAsPristine();
    } catch (error) {
      this.errorMessage.set(getServerErrorMessage(error, 'Could not save the company. Please try again.'));
    } finally {
      this.saving.set(false);
    }
  }

  async cancel(): Promise<void> {
    if (!await this.changes.confirmDiscard()) return;
    this.restoreForm();
    if (!this.company()) {
      this.companyService.clearSelection();
      this.companyService.stopCreatingCompany();
    }
  }

  private restoreForm(): void {
    const selectedCompany = this.company();

    if (selectedCompany) {
      this.rebuildForm(selectedCompany);
      this.form.markAsPristine();
      this.form.markAsUntouched();
      return;
    }

    this.resetForm();
  }

}
