import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Driver, DriverStatus } from '../../core/models/tms.models';
import { TmsStoreService } from '../../core/services/tms-store.service';
import { ToastService } from '../../core/services/toast.service';
import { daysUntil } from '../../core/utils/formatters';
import { AppIconComponent } from '../../shared/components/app-icon/app-icon.component';
import { ConfirmDialogComponent } from '../../shared/components/confirm-dialog/confirm-dialog.component';
import { AppCellDirective, DataTableComponent, TableColumn } from '../../shared/components/data-table/data-table.component';
import { ModalDrawerComponent } from '../../shared/components/modal-drawer/modal-drawer.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { SearchableSelectComponent, SelectOption } from '../../shared/components/searchable-select/searchable-select.component';
import { StatCardComponent } from '../../shared/components/stat-card/stat-card.component';
import { StatusBadgeComponent } from '../../shared/components/status-badge/status-badge.component';

@Component({
  selector: 'app-drivers',
  standalone: true,
  imports: [
    ReactiveFormsModule,
    AppIconComponent,
    PageHeaderComponent,
    StatCardComponent,
    StatusBadgeComponent,
    DataTableComponent,
    AppCellDirective,
    ModalDrawerComponent,
    ConfirmDialogComponent,
    SearchableSelectComponent
  ],
  templateUrl: './drivers.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class DriversComponent {
  protected readonly store = inject(TmsStoreService);
  private readonly fb = inject(FormBuilder);
  private readonly toast = inject(ToastService);

  protected readonly statusFilter = signal<'All' | DriverStatus>('All');
  protected readonly searchTerm = signal<string>('');
  protected readonly drawerOpen = signal<boolean>(false);
  protected readonly editingId = signal<string | null>(null);
  protected readonly deleteTarget = signal<Driver | null>(null);

  protected readonly statusFilterOptions: SelectOption[] = [
    { value: 'All', label: 'All Statuses' },
    { value: 'Available', label: 'Available' },
    { value: 'On Trip', label: 'On Trip' },
    { value: 'Off Duty', label: 'Off Duty' },
    { value: 'On Leave', label: 'On Leave' }
  ];

  protected readonly driverStatusOptions = this.statusFilterOptions.slice(1);

  protected readonly licenseClassOptions: SelectOption[] = [
    { value: 'Class A', label: 'Class A' },
    { value: 'Class B', label: 'Class B' },
    { value: 'Class C', label: 'Class C' }
  ];

  protected readonly vehicleOptions = computed<SelectOption[]>(() => [
    { value: '', label: '-- Unassigned --' },
    ...this.store.vehicles().map((v) => ({
      value: v.id,
      label: `${v.unitNumber} (${v.make} ${v.model})`,
      sublabel: `${v.type} · ${v.status}`
    }))
  ]);

  protected readonly columns: TableColumn<Driver>[] = [
    { key: 'fullName', label: 'Driver', sortable: true },
    { key: 'licenseNumber', label: 'CDL & Expiry', sortable: true },
    { key: 'vehicle', label: 'Assigned Unit & Hub' },
    { key: 'performance', label: 'Safety & On-Time', sortable: true, valueFn: (d) => d.safetyScore },
    { key: 'status', label: 'Status', sortable: true },
    { key: 'actions', label: 'Actions', align: 'right' }
  ];

  protected readonly form = this.fb.nonNullable.group({
    employeeCode: ['', Validators.required],
    fullName: ['', [Validators.required, Validators.minLength(3)]],
    phone: ['', Validators.required],
    email: ['', [Validators.required, Validators.email]],
    licenseNumber: ['', Validators.required],
    licenseClass: ['Class A' as Driver['licenseClass'], Validators.required],
    licenseExpiry: ['2027-12-31', Validators.required],
    hireDate: ['2024-01-15', Validators.required],
    status: ['Available' as DriverStatus, Validators.required],
    assignedVehicleId: [''],
    homeHub: ['Chicago Central Hub', Validators.required],
    safetyScore: [96, [Validators.required, Validators.min(50), Validators.max(100)]],
    onTimeRate: [96, [Validators.required, Validators.min(50), Validators.max(100)]],
    totalTrips: [0, [Validators.required, Validators.min(0)]]
  });

  protected readonly filteredDrivers = computed(() => {
    const status = this.statusFilter();
    const q = this.searchTerm().trim().toLowerCase();
    return this.store.drivers().filter((d) => {
      if (status !== 'All' && d.status !== status) return false;
      if (!q) return true;
      return (
        d.fullName.toLowerCase().includes(q) ||
        d.employeeCode.toLowerCase().includes(q) ||
        d.licenseNumber.toLowerCase().includes(q) ||
        d.homeHub.toLowerCase().includes(q)
      );
    });
  });

  protected readonly availableDriversCount = computed(
    () => this.store.drivers().filter((d) => d.status === 'Available').length
  );

  protected readonly avgSafetyScore = computed(() => {
    const list = this.store.drivers();
    if (!list.length) return 0;
    return (list.reduce((s, d) => s + d.safetyScore, 0) / list.length).toFixed(1);
  });

  protected readonly avgOnTimeRate = computed(() => {
    const list = this.store.drivers();
    if (!list.length) return 0;
    return (list.reduce((s, d) => s + d.onTimeRate, 0) / list.length).toFixed(1);
  });

  protected vehicleUnit(vehicleId?: string): string {
    if (!vehicleId) return 'Unassigned';
    return this.store.vehicles().find((v) => v.id === vehicleId)?.unitNumber ?? 'Unassigned';
  }

  protected cdlExpiringSoon(dateIso: string): boolean {
    return daysUntil(dateIso) <= this.store.settings().complianceAlertDays;
  }

  protected openCreate(): void {
    this.editingId.set(null);
    this.form.reset({
      employeeCode: `EMP-0${Math.floor(465 + Math.random() * 90)}`,
      fullName: '',
      phone: '',
      email: '',
      licenseNumber: '',
      licenseClass: 'Class A',
      licenseExpiry: '2028-06-30',
      hireDate: '2026-01-10',
      status: 'Available',
      assignedVehicleId: '',
      homeHub: 'Chicago Central Hub',
      safetyScore: 96,
      onTimeRate: 97,
      totalTrips: 0
    });
    this.drawerOpen.set(true);
  }

  protected openEdit(driver: Driver): void {
    this.editingId.set(driver.id);
    this.form.reset({
      employeeCode: driver.employeeCode,
      fullName: driver.fullName,
      phone: driver.phone,
      email: driver.email,
      licenseNumber: driver.licenseNumber,
      licenseClass: driver.licenseClass,
      licenseExpiry: driver.licenseExpiry,
      hireDate: driver.hireDate,
      status: driver.status,
      assignedVehicleId: driver.assignedVehicleId ?? '',
      homeHub: driver.homeHub,
      safetyScore: driver.safetyScore,
      onTimeRate: driver.onTimeRate,
      totalTrips: driver.totalTrips
    });
    this.drawerOpen.set(true);
  }

  protected submitForm(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const raw = this.form.getRawValue();
    const saved = this.store.saveDriver(
      {
        ...raw,
        safetyScore: Number(raw.safetyScore),
        onTimeRate: Number(raw.onTimeRate),
        totalTrips: Number(raw.totalTrips),
        assignedVehicleId: raw.assignedVehicleId || undefined
      },
      this.editingId() ?? undefined
    );
    if (raw.assignedVehicleId) {
      this.store.assignDriverToVehicle(raw.assignedVehicleId, saved.id);
    }
    this.drawerOpen.set(false);
    this.toast.success(
      this.editingId() ? 'Driver profile updated' : 'Driver onboarded',
      `${raw.fullName} saved to driver roster.`
    );
  }

  protected confirmDelete(): void {
    const target = this.deleteTarget();
    if (!target) return;
    this.store.deleteDriver(target.id);
    this.deleteTarget.set(null);
    this.toast.info('Driver removed', `${target.fullName} removed from roster.`);
  }
}
