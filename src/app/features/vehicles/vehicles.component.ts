import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { FuelType, Vehicle, VehicleStatus, VehicleType } from '../../core/models/tms.models';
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
  selector: 'app-vehicles',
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
  templateUrl: './vehicles.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class VehiclesComponent {
  protected readonly store = inject(TmsStoreService);
  private readonly fb = inject(FormBuilder);
  private readonly toast = inject(ToastService);

  protected readonly statusFilter = signal<'All' | VehicleStatus>('All');
  protected readonly typeFilter = signal<'All' | VehicleType>('All');
  protected readonly searchTerm = signal<string>('');
  protected readonly drawerOpen = signal<boolean>(false);
  protected readonly editingId = signal<string | null>(null);
  protected readonly viewingVehicle = signal<Vehicle | null>(null);
  protected readonly deleteTarget = signal<Vehicle | null>(null);

  protected readonly statusFilterOptions: SelectOption[] = [
    { value: 'All', label: 'All Statuses' },
    { value: 'Available', label: 'Available' },
    { value: 'On Trip', label: 'On Trip' },
    { value: 'Maintenance', label: 'Maintenance' },
    { value: 'Out of Service', label: 'Out of Service' }
  ];

  protected readonly typeFilterOptions: SelectOption[] = [
    { value: 'All', label: 'All Vehicle Types' },
    { value: 'Semi-Truck', label: 'Semi-Truck' },
    { value: 'Reefer', label: 'Reefer' },
    { value: 'Box Truck', label: 'Box Truck' },
    { value: 'Flatbed', label: 'Flatbed' },
    { value: 'Cargo Van', label: 'Cargo Van' }
  ];

  protected readonly vehicleTypeOptions = this.typeFilterOptions.slice(1);
  protected readonly vehicleStatusOptions = this.statusFilterOptions.slice(1);

  protected readonly fuelTypeOptions: SelectOption[] = [
    { value: 'Diesel', label: 'Diesel' },
    { value: 'Electric', label: 'Electric' },
    { value: 'Gasoline', label: 'Gasoline' },
    { value: 'CNG', label: 'CNG' }
  ];

  protected readonly driverOptions = computed<SelectOption[]>(() => [
    { value: '', label: '-- Unassigned --' },
    ...this.store.drivers().map((d) => ({
      value: d.id,
      label: d.fullName,
      sublabel: `${d.licenseClass} · ${d.status}`
    }))
  ]);

  protected readonly columns: TableColumn<Vehicle>[] = [
    { key: 'unitNumber', label: 'Unit & VIN', sortable: true },
    { key: 'specs', label: 'Make & Type', sortable: true, valueFn: (v) => v.make },
    { key: 'driver', label: 'Assigned Driver' },
    { key: 'odometerKm', label: 'Odometer', sortable: true, align: 'right' },
    { key: 'compliance', label: 'Insurance / Reg.' },
    { key: 'status', label: 'Status', sortable: true },
    { key: 'actions', label: 'Actions', align: 'right' }
  ];

  protected readonly form = this.fb.nonNullable.group({
    unitNumber: ['', [Validators.required, Validators.minLength(3)]],
    vin: ['', [Validators.required, Validators.minLength(11), Validators.maxLength(17)]],
    licensePlate: ['', [Validators.required, Validators.minLength(4)]],
    make: ['', Validators.required],
    model: ['', Validators.required],
    year: [2024, [Validators.required, Validators.min(2005), Validators.max(2028)]],
    type: ['Semi-Truck' as VehicleType, Validators.required],
    fuelType: ['Diesel' as FuelType, Validators.required],
    capacityKg: [20000, [Validators.required, Validators.min(500)]],
    odometerKm: [45000, [Validators.required, Validators.min(0)]],
    nextServiceKm: [60000, [Validators.required, Validators.min(1000)]],
    status: ['Available' as VehicleStatus, Validators.required],
    assignedDriverId: [''],
    currentLocation: ['Chicago Central Hub', Validators.required],
    insuranceExpiry: ['2027-06-30', Validators.required],
    registrationExpiry: ['2027-06-30', Validators.required]
  });

  protected readonly filteredVehicles = computed(() => {
    const status = this.statusFilter();
    const type = this.typeFilter();
    const q = this.searchTerm().trim().toLowerCase();
    return this.store.vehicles().filter((v) => {
      if (status !== 'All' && v.status !== status) return false;
      if (type !== 'All' && v.type !== type) return false;
      if (!q) return true;
      return (
        v.unitNumber.toLowerCase().includes(q) ||
        v.licensePlate.toLowerCase().includes(q) ||
        v.vin.toLowerCase().includes(q) ||
        `${v.make} ${v.model}`.toLowerCase().includes(q)
      );
    });
  });

  protected readonly inMaintenanceCount = computed(
    () => this.store.vehicles().filter((v) => v.status === 'Maintenance').length
  );

  protected readonly onTripCount = computed(
    () => this.store.vehicles().filter((v) => v.status === 'On Trip').length
  );

  protected driverName(driverId?: string): string {
    if (!driverId) return 'Unassigned';
    return this.store.drivers().find((d) => d.id === driverId)?.fullName ?? 'Unassigned';
  }

  protected expiryDays(iso: string): number {
    return daysUntil(iso);
  }

  protected openCreate(): void {
    this.editingId.set(null);
    this.form.reset({
      unitNumber: `TRK-${Math.floor(109 + Math.random() * 80)}`,
      vin: '',
      licensePlate: '',
      make: 'Freightliner',
      model: 'Cascadia 126',
      year: 2024,
      type: 'Semi-Truck',
      fuelType: 'Diesel',
      capacityKg: 20000,
      odometerKm: 25000,
      nextServiceKm: 40000,
      status: 'Available',
      assignedDriverId: '',
      currentLocation: 'Chicago Central Hub',
      insuranceExpiry: '2027-08-30',
      registrationExpiry: '2027-08-30'
    });
    this.drawerOpen.set(true);
  }

  protected openEdit(vehicle: Vehicle): void {
    this.editingId.set(vehicle.id);
    this.form.reset({
      unitNumber: vehicle.unitNumber,
      vin: vehicle.vin,
      licensePlate: vehicle.licensePlate,
      make: vehicle.make,
      model: vehicle.model,
      year: vehicle.year,
      type: vehicle.type,
      fuelType: vehicle.fuelType,
      capacityKg: vehicle.capacityKg,
      odometerKm: vehicle.odometerKm,
      nextServiceKm: vehicle.nextServiceKm,
      status: vehicle.status,
      assignedDriverId: vehicle.assignedDriverId ?? '',
      currentLocation: vehicle.currentLocation,
      insuranceExpiry: vehicle.insuranceExpiry,
      registrationExpiry: vehicle.registrationExpiry
    });
    this.drawerOpen.set(true);
  }

  protected submitForm(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const raw = this.form.getRawValue();
    const saved = this.store.saveVehicle(
      {
        ...raw,
        year: Number(raw.year),
        capacityKg: Number(raw.capacityKg),
        odometerKm: Number(raw.odometerKm),
        nextServiceKm: Number(raw.nextServiceKm),
        assignedDriverId: raw.assignedDriverId || undefined
      },
      this.editingId() ?? undefined
    );
    if (raw.assignedDriverId) {
      this.store.assignDriverToVehicle(saved.id, raw.assignedDriverId);
    }
    this.drawerOpen.set(false);
    this.toast.success(
      this.editingId() ? 'Vehicle updated' : 'Vehicle registered',
      `${raw.unitNumber} saved to fleet registry.`
    );
  }

  protected confirmDelete(): void {
    const target = this.deleteTarget();
    if (!target) return;
    this.store.deleteVehicle(target.id);
    this.deleteTarget.set(null);
    this.toast.info('Vehicle removed', `${target.unitNumber} deleted from registry.`);
  }
}
