import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { SystemSettings } from '../../core/models/tms.models';
import { TmsStoreService } from '../../core/services/tms-store.service';
import { ToastService } from '../../core/services/toast.service';
import { AppIconComponent } from '../../shared/components/app-icon/app-icon.component';
import { ConfirmDialogComponent } from '../../shared/components/confirm-dialog/confirm-dialog.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { SearchableSelectComponent, SelectOption } from '../../shared/components/searchable-select/searchable-select.component';

@Component({
  selector: 'app-settings',
  standalone: true,
  imports: [ReactiveFormsModule, AppIconComponent, PageHeaderComponent, ConfirmDialogComponent, SearchableSelectComponent],
  templateUrl: './settings.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class SettingsComponent {
  protected readonly store = inject(TmsStoreService);
  private readonly fb = inject(FormBuilder);
  private readonly toast = inject(ToastService);

  protected readonly resetConfirmOpen = signal<boolean>(false);

  protected readonly currencyOptions: SelectOption[] = [
    { value: 'USD', label: 'USD ($)', sublabel: 'US Dollar' },
    { value: 'EUR', label: 'EUR (€)', sublabel: 'Euro' },
    { value: 'GBP', label: 'GBP (£)', sublabel: 'British Pound' }
  ];

  protected readonly distanceUnitOptions: SelectOption[] = [
    { value: 'km', label: 'Kilometers (km)' },
    { value: 'mi', label: 'Miles (mi)' }
  ];

  protected readonly fuelUnitOptions: SelectOption[] = [
    { value: 'L', label: 'Liters (L)' },
    { value: 'gal', label: 'Gallons (gal)' }
  ];

  protected readonly form = this.fb.nonNullable.group({
    companyName: [this.store.settings().companyName, [Validators.required, Validators.minLength(2)]],
    companyCode: [this.store.settings().companyCode, Validators.required],
    supportEmail: [this.store.settings().supportEmail, [Validators.required, Validators.email]],
    dispatchPhone: [this.store.settings().dispatchPhone, Validators.required],
    headquarters: [this.store.settings().headquarters, Validators.required],
    currency: [this.store.settings().currency as SystemSettings['currency'], Validators.required],
    distanceUnit: [this.store.settings().distanceUnit as SystemSettings['distanceUnit'], Validators.required],
    fuelUnit: [this.store.settings().fuelUnit as SystemSettings['fuelUnit'], Validators.required],
    defaultTaxPct: [this.store.settings().defaultTaxPct, [Validators.required, Validators.min(0), Validators.max(30)]],
    autoAssignNotifications: [this.store.settings().autoAssignNotifications],
    complianceAlertDays: [this.store.settings().complianceAlertDays, [Validators.required, Validators.min(7), Validators.max(90)]],
    invoicePrefix: [this.store.settings().invoicePrefix, Validators.required]
  });

  protected saveSettings(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const raw = this.form.getRawValue();
    this.store.updateSettings({
      ...raw,
      defaultTaxPct: Number(raw.defaultTaxPct),
      complianceAlertDays: Number(raw.complianceAlertDays)
    });
    this.toast.success('Settings saved', 'System preferences updated across all ERP modules.');
  }

  protected confirmReset(): void {
    this.store.resetDemoData();
    this.form.reset(this.store.settings());
    this.resetConfirmOpen.set(false);
    this.toast.info('Workspace reset', 'Default sample fleet, dispatch, and billing data restored.');
  }
}
