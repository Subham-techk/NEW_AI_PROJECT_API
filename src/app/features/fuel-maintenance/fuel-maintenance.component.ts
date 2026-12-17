import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { FuelLog, MaintenanceRecord, MaintenanceStatus, MaintenanceType } from '../../core/models/tms.models';
import { TmsStoreService } from '../../core/services/tms-store.service';
import { ToastService } from '../../core/services/toast.service';
import { formatCurrency } from '../../core/utils/formatters';
import { AppIconComponent } from '../../shared/components/app-icon/app-icon.component';
import { ConfirmDialogComponent } from '../../shared/components/confirm-dialog/confirm-dialog.component';
import { AppCellDirective, DataTableComponent, TableColumn } from '../../shared/components/data-table/data-table.component';
import { ModalDrawerComponent } from '../../shared/components/modal-drawer/modal-drawer.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { SearchableSelectComponent, SelectOption } from '../../shared/components/searchable-select/searchable-select.component';
import { StatCardComponent } from '../../shared/components/stat-card/stat-card.component';
import { StatusBadgeComponent } from '../../shared/components/status-badge/status-badge.component';

@Component({
  selector: 'app-fuel-maintenance',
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
  templateUrl: './fuel-maintenance.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class FuelMaintenanceComponent {
  protected readonly store = inject(TmsStoreService);
  private readonly fb = inject(FormBuilder);
  private readonly toast = inject(ToastService);

  protected readonly activeTab = signal<'fuel' | 'maintenance'>('fuel');
  protected readonly searchTerm = signal<string>('');
  protected readonly fuelDrawerOpen = signal<boolean>(false);
  protected readonly maintDrawerOpen = signal<boolean>(false);
  protected readonly editingFuelId = signal<string | null>(null);
  protected readonly editingMaintId = signal<string | null>(null);
  protected readonly deleteFuelTarget = signal<FuelLog | null>(null);
  protected readonly deleteMaintTarget = signal<MaintenanceRecord | null>(null);

  protected readonly vehicleOptions = computed<SelectOption[]>(() =>
    this.store.vehicles().map((v) => ({
      value: v.id,
      label: v.unitNumber,
      sublabel: `${v.make} ${v.model} · ${v.status}`
    }))
  );

  protected readonly driverOptions = computed<SelectOption[]>(() =>
    this.store.drivers().map((d) => ({
      value: d.id,
      label: d.fullName,
      sublabel: `${d.employeeCode} · ${d.homeHub}`
    }))
  );

  protected readonly vendorOptions = computed<SelectOption[]>(() => [
    { value: '', label: 'Internal Fleet Workshop' },
    ...this.store.vendors().map((p) => ({
      value: p.id,
      label: p.companyName,
      sublabel: p.category
    }))
  ]);

  protected readonly maintTypeOptions: SelectOption[] = [
    { value: 'Preventive', label: 'Preventive' },
    { value: 'Corrective', label: 'Corrective' },
    { value: 'Inspection', label: 'Inspection' },
    { value: 'Tire Service', label: 'Tire Service' }
  ];

  protected readonly maintStatusOptions: SelectOption[] = [
    { value: 'Scheduled', label: 'Scheduled' },
    { value: 'In Progress', label: 'In Progress' },
    { value: 'Completed', label: 'Completed' }
  ];

  protected readonly fuelColumns: TableColumn<FuelLog>[] = [
    { key: 'date', label: 'Date & Card', sortable: true },
    { key: 'vehicleUnit', label: 'Vehicle & Driver', sortable: true },
    { key: 'station', label: 'Station' },
    { key: 'liters', label: 'Volume & Price', sortable: true, align: 'right' },
    { key: 'totalCost', label: 'Total Cost', sortable: true, align: 'right' },
    { key: 'actions', label: 'Actions', align: 'right' }
  ];

  protected readonly maintColumns: TableColumn<MaintenanceRecord>[] = [
    { key: 'workOrderNo', label: 'Work Order', sortable: true },
    { key: 'vehicleUnit', label: 'Vehicle & Type', sortable: true },
    { key: 'vendorName', label: 'Workshop & Scope' },
    { key: 'scheduledDate', label: 'Scheduled / Odo', sortable: true },
    { key: 'estimatedCost', label: 'Cost', sortable: true, align: 'right' },
    { key: 'status', label: 'Status', sortable: true },
    { key: 'actions', label: 'Actions', align: 'right' }
  ];

  protected readonly fuelForm = this.fb.nonNullable.group({
    date: ['2026-12-08', Validators.required],
    vehicleId: ['', Validators.required],
    driverId: ['', Validators.required],
    station: ['', Validators.required],
    liters: [300, [Validators.required, Validators.min(5)]],
    pricePerLiter: [1.05, [Validators.required, Validators.min(0.2)]],
    odometerKm: [115000, [Validators.required, Validators.min(0)]],
    fuelCardLast4: ['4821', [Validators.required, Validators.minLength(4), Validators.maxLength(4)]]
  });

  protected readonly maintForm = this.fb.nonNullable.group({
    workOrderNo: ['', Validators.required],
    vehicleId: ['', Validators.required],
    vendorId: [''],
    type: ['Preventive' as MaintenanceType, Validators.required],
    description: ['', [Validators.required, Validators.minLength(5)]],
    scheduledDate: ['2026-12-10', Validators.required],
    odometerKm: [120000, [Validators.required, Validators.min(0)]],
    estimatedCost: [850, [Validators.required, Validators.min(10)]],
    status: ['Scheduled' as MaintenanceStatus, Validators.required]
  });

  protected readonly filteredFuelLogs = computed(() => {
    const q = this.searchTerm().trim().toLowerCase();
    return this.store.fuelLogs().filter((f) => {
      if (!q) return true;
      return (
        f.vehicleUnit.toLowerCase().includes(q) ||
        f.driverName.toLowerCase().includes(q) ||
        f.station.toLowerCase().includes(q)
      );
    });
  });

  protected readonly filteredMaintRecords = computed(() => {
    const q = this.searchTerm().trim().toLowerCase();
    return this.store.maintenanceRecords().filter((m) => {
      if (!q) return true;
      return (
        m.workOrderNo.toLowerCase().includes(q) ||
        m.vehicleUnit.toLowerCase().includes(q) ||
        m.vendorName.toLowerCase().includes(q) ||
        m.description.toLowerCase().includes(q)
      );
    });
  });

  protected readonly totalLiters = computed(() =>
    this.store.fuelLogs().reduce((s, f) => s + f.liters, 0)
  );

  protected readonly totalMaintenanceSpend = computed(() =>
    this.store.maintenanceRecords().reduce((s, m) => s + m.estimatedCost, 0)
  );

  protected money(val: number): string {
    return formatCurrency(val, this.store.settings().currency);
  }

  protected openCreateActive(): void {
    if (this.activeTab() === 'fuel') {
      this.openCreateFuel();
    } else {
      this.openCreateMaint();
    }
  }

  protected openCreateFuel(): void {
    this.editingFuelId.set(null);
    const v = this.store.vehicles()[0];
    const d = this.store.drivers()[0];
    this.fuelForm.reset({
      date: '2026-12-08',
      vehicleId: v?.id ?? '',
      driverId: d?.id ?? '',
      station: 'Pilot Travel Center - Interstate Hub',
      liters: 340,
      pricePerLiter: 1.04,
      odometerKm: v?.odometerKm ?? 100000,
      fuelCardLast4: '4821'
    });
    this.fuelDrawerOpen.set(true);
  }

  protected openEditFuel(item: FuelLog): void {
    this.editingFuelId.set(item.id);
    this.fuelForm.reset({
      date: item.date,
      vehicleId: item.vehicleId,
      driverId: item.driverId,
      station: item.station,
      liters: item.liters,
      pricePerLiter: item.pricePerLiter,
      odometerKm: item.odometerKm,
      fuelCardLast4: item.fuelCardLast4
    });
    this.fuelDrawerOpen.set(true);
  }

  protected submitFuel(): void {
    if (this.fuelForm.invalid) {
      this.fuelForm.markAllAsTouched();
      return;
    }
    const raw = this.fuelForm.getRawValue();
    const vehicle = this.store.vehicles().find((v) => v.id === raw.vehicleId);
    const driver = this.store.drivers().find((d) => d.id === raw.driverId);
    const totalCost = Number((Number(raw.liters) * Number(raw.pricePerLiter)).toFixed(2));

    this.store.saveFuelLog(
      {
        date: raw.date,
        vehicleId: raw.vehicleId,
        vehicleUnit: vehicle?.unitNumber ?? 'Unit',
        driverId: raw.driverId,
        driverName: driver?.fullName ?? 'Driver',
        station: raw.station,
        liters: Number(raw.liters),
        pricePerLiter: Number(raw.pricePerLiter),
        totalCost,
        odometerKm: Number(raw.odometerKm),
        fuelCardLast4: raw.fuelCardLast4
      },
      this.editingFuelId() ?? undefined
    );
    this.fuelDrawerOpen.set(false);
    this.toast.success(
      this.editingFuelId() ? 'Fuel log updated' : 'Fuel entry recorded',
      `${raw.liters} L logged (${this.money(totalCost)}).`
    );
  }

  protected openCreateMaint(): void {
    this.editingMaintId.set(null);
    const v = this.store.vehicles()[0];
    const vendor = this.store.vendors()[0];
    this.maintForm.reset({
      workOrderNo: `WO-2026-${Math.floor(315 + Math.random() * 80)}`,
      vehicleId: v?.id ?? '',
      vendorId: vendor?.id ?? '',
      type: 'Preventive',
      description: '',
      scheduledDate: '2026-12-12',
      odometerKm: v?.odometerKm ?? 100000,
      estimatedCost: 920,
      status: 'Scheduled'
    });
    this.maintDrawerOpen.set(true);
  }

  protected openEditMaint(item: MaintenanceRecord): void {
    this.editingMaintId.set(item.id);
    this.maintForm.reset({
      workOrderNo: item.workOrderNo,
      vehicleId: item.vehicleId,
      vendorId: item.vendorId ?? '',
      type: item.type,
      description: item.description,
      scheduledDate: item.scheduledDate,
      odometerKm: item.odometerKm,
      estimatedCost: item.estimatedCost,
      status: item.status
    });
    this.maintDrawerOpen.set(true);
  }

  protected submitMaint(): void {
    if (this.maintForm.invalid) {
      this.maintForm.markAllAsTouched();
      return;
    }
    const raw = this.maintForm.getRawValue();
    const vehicle = this.store.vehicles().find((v) => v.id === raw.vehicleId);
    const vendor = this.store.vendors().find((p) => p.id === raw.vendorId);

    this.store.saveMaintenanceRecord(
      {
        workOrderNo: raw.workOrderNo,
        vehicleId: raw.vehicleId,
        vehicleUnit: vehicle?.unitNumber ?? 'Unit',
        vendorId: vendor?.id,
        vendorName: vendor?.companyName ?? 'Internal Workshop',
        type: raw.type,
        description: raw.description,
        scheduledDate: raw.scheduledDate,
        odometerKm: Number(raw.odometerKm),
        estimatedCost: Number(raw.estimatedCost),
        status: raw.status
      },
      this.editingMaintId() ?? undefined
    );
    this.maintDrawerOpen.set(false);
    this.toast.success(
      this.editingMaintId() ? 'Work order updated' : 'Work order scheduled',
      `${raw.workOrderNo} saved.`
    );
  }

  protected confirmDeleteFuel(): void {
    const target = this.deleteFuelTarget();
    if (!target) return;
    this.store.deleteFuelLog(target.id);
    this.deleteFuelTarget.set(null);
    this.toast.info('Fuel log deleted');
  }

  protected confirmDeleteMaint(): void {
    const target = this.deleteMaintTarget();
    if (!target) return;
    this.store.deleteMaintenanceRecord(target.id);
    this.deleteMaintTarget.set(null);
    this.toast.info('Work order deleted');
  }
}
