import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Trip, TripPriority, TripStatus } from '../../core/models/tms.models';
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
  selector: 'app-trips',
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
  templateUrl: './trips.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class TripsComponent {
  protected readonly store = inject(TmsStoreService);
  private readonly fb = inject(FormBuilder);
  private readonly toast = inject(ToastService);

  protected readonly statusFilter = signal<'All' | TripStatus>('All');
  protected readonly searchTerm = signal<string>('');
  protected readonly drawerOpen = signal<boolean>(false);
  protected readonly editingId = signal<string | null>(null);
  protected readonly viewingTrip = signal<Trip | null>(null);
  protected readonly deleteTarget = signal<Trip | null>(null);

  protected readonly statuses: ('All' | TripStatus)[] = [
    'All',
    'Pending',
    'Assigned',
    'In Transit',
    'Delivered',
    'Cancelled'
  ];

  protected readonly priorityOptions: SelectOption[] = [
    { value: 'Standard', label: 'Standard' },
    { value: 'Express', label: 'Express' },
    { value: 'Priority', label: 'Priority' }
  ];

  protected readonly tripStatusOptions: SelectOption[] = [
    { value: 'Pending', label: 'Pending' },
    { value: 'Assigned', label: 'Assigned' },
    { value: 'In Transit', label: 'In Transit' },
    { value: 'Delivered', label: 'Delivered' },
    { value: 'Cancelled', label: 'Cancelled' }
  ];

  protected readonly customerOptions = computed<SelectOption[]>(() =>
    this.store.customers().map((c) => ({
      value: c.id,
      label: c.companyName,
      sublabel: `${c.city} · ${c.paymentTerms}`
    }))
  );

  protected readonly routeOptions = computed<SelectOption[]>(() =>
    this.store.routes().map((r) => ({
      value: r.id,
      label: `${r.routeCode} — ${r.originName} → ${r.destinationName}`,
      sublabel: `${r.distanceKm} km · Base ${this.money(r.baseRate)}`
    }))
  );

  protected readonly vehicleOptions = computed<SelectOption[]>(() => [
    { value: '', label: '-- Unassigned --' },
    ...this.store.vehicles().map((v) => ({
      value: v.id,
      label: `${v.unitNumber} (${v.make} ${v.model})`,
      sublabel: `${v.type} · ${v.status}`
    }))
  ]);

  protected readonly driverOptions = computed<SelectOption[]>(() => [
    { value: '', label: '-- Unassigned --' },
    ...this.store.drivers().map((d) => ({
      value: d.id,
      label: d.fullName,
      sublabel: `${d.licenseClass} · ${d.status}`
    }))
  ]);

  protected readonly columns: TableColumn<Trip>[] = [
    { key: 'bookingRef', label: 'Booking', sortable: true },
    { key: 'lane', label: 'Route & Cargo', sortable: true, valueFn: (r) => r.origin },
    { key: 'assignment', label: 'Vehicle & Driver' },
    { key: 'schedule', label: 'Pickup / ETA', sortable: true, valueFn: (r) => r.pickupDate },
    { key: 'freightRate', label: 'Rate', sortable: true, align: 'right' },
    { key: 'progress', label: 'Progress' },
    { key: 'status', label: 'Status', sortable: true },
    { key: 'actions', label: 'Actions', align: 'right' }
  ];

  protected readonly form = this.fb.nonNullable.group({
    bookingRef: ['', [Validators.required, Validators.minLength(4)]],
    customerId: ['', Validators.required],
    routeId: ['', Validators.required],
    vehicleId: [''],
    driverId: [''],
    cargoDescription: ['', [Validators.required, Validators.minLength(3)]],
    weightKg: [12000, [Validators.required, Validators.min(100), Validators.max(45000)]],
    pickupDate: ['2026-12-09', Validators.required],
    etaDate: ['2026-12-10', Validators.required],
    freightRate: [1500, [Validators.required, Validators.min(50)]],
    priority: ['Standard' as TripPriority, Validators.required],
    status: ['Pending' as TripStatus, Validators.required],
    notes: ['']
  });

  protected readonly filteredTrips = computed(() => {
    const status = this.statusFilter();
    const q = this.searchTerm().trim().toLowerCase();
    return this.store.trips().filter((t) => {
      if (status !== 'All' && t.status !== status) return false;
      if (!q) return true;
      return (
        t.bookingRef.toLowerCase().includes(q) ||
        t.customerName.toLowerCase().includes(q) ||
        t.origin.toLowerCase().includes(q) ||
        t.destination.toLowerCase().includes(q) ||
        (t.driverName ?? '').toLowerCase().includes(q) ||
        (t.vehicleUnit ?? '').toLowerCase().includes(q)
      );
    });
  });

  protected readonly totalBookedValue = computed(() =>
    this.store
      .trips()
      .filter((t) => t.status !== 'Cancelled')
      .reduce((sum, t) => sum + t.freightRate, 0)
  );

  protected countByStatus(status: 'All' | TripStatus): number {
    const list = this.store.trips();
    return status === 'All' ? list.length : list.filter((t) => t.status === status).length;
  }

  protected money(val: number): string {
    return formatCurrency(val, this.store.settings().currency);
  }

  protected openCreate(): void {
    this.editingId.set(null);
    const defaultCustomer = this.store.customers()[0];
    const defaultRoute = this.store.routes()[0];
    this.form.reset({
      bookingRef: `BK-2026-${Math.floor(8851 + Math.random() * 140)}`,
      customerId: defaultCustomer?.id ?? '',
      routeId: defaultRoute?.id ?? '',
      vehicleId: '',
      driverId: '',
      cargoDescription: '',
      weightKg: 14000,
      pickupDate: '2026-12-09',
      etaDate: '2026-12-11',
      freightRate: defaultRoute?.baseRate ?? 1800,
      priority: 'Standard',
      status: 'Pending',
      notes: ''
    });
    this.drawerOpen.set(true);
  }

  protected openEdit(trip: Trip): void {
    this.editingId.set(trip.id);
    this.form.reset({
      bookingRef: trip.bookingRef,
      customerId: trip.customerId,
      routeId: trip.routeId,
      vehicleId: trip.vehicleId ?? '',
      driverId: trip.driverId ?? '',
      cargoDescription: trip.cargoDescription,
      weightKg: trip.weightKg,
      pickupDate: trip.pickupDate,
      etaDate: trip.etaDate,
      freightRate: trip.freightRate,
      priority: trip.priority,
      status: trip.status,
      notes: trip.notes ?? ''
    });
    this.drawerOpen.set(true);
  }

  protected onRouteChanged(): void {
    const route = this.store.routes().find((r) => r.id === this.form.controls.routeId.value);
    if (route && !this.editingId()) {
      this.form.patchValue({ freightRate: route.baseRate });
    }
  }

  protected submitForm(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const raw = this.form.getRawValue();
    const customer = this.store.customers().find((c) => c.id === raw.customerId);
    const route = this.store.routes().find((r) => r.id === raw.routeId);
    const vehicle = this.store.vehicles().find((v) => v.id === raw.vehicleId);
    const driver = this.store.drivers().find((d) => d.id === raw.driverId);

    const progressMap: Record<TripStatus, number> = {
      Pending: 10,
      Assigned: 25,
      'In Transit': 60,
      Delivered: 100,
      Cancelled: 0
    };

    let status = raw.status;
    if (status === 'Pending' && vehicle && driver) {
      status = 'Assigned';
    }

    this.store.saveTrip(
      {
        bookingRef: raw.bookingRef,
        customerId: raw.customerId,
        customerName: customer?.companyName ?? 'Customer',
        routeId: raw.routeId,
        origin: route?.originName ?? 'Origin Hub',
        destination: route?.destinationName ?? 'Destination Hub',
        distanceKm: route?.distanceKm ?? 450,
        vehicleId: vehicle?.id,
        vehicleUnit: vehicle?.unitNumber,
        driverId: driver?.id,
        driverName: driver?.fullName,
        cargoDescription: raw.cargoDescription,
        weightKg: Number(raw.weightKg),
        pickupDate: raw.pickupDate,
        etaDate: raw.etaDate,
        freightRate: Number(raw.freightRate),
        priority: raw.priority,
        status,
        progressPct: progressMap[status],
        notes: raw.notes || undefined
      },
      this.editingId() ?? undefined
    );

    this.drawerOpen.set(false);
    this.toast.success(
      this.editingId() ? 'Trip booking updated' : 'Trip booking created',
      `${raw.bookingRef} saved to dispatch board.`
    );
  }

  protected advanceStatus(trip: Trip, nextStatus: TripStatus): void {
    this.store.updateTripStatus(trip.id, nextStatus);
    this.toast.success('Dispatch status updated', `${trip.bookingRef} marked as ${nextStatus}.`);
  }

  protected confirmDelete(): void {
    const target = this.deleteTarget();
    if (!target) return;
    this.store.deleteTrip(target.id);
    this.deleteTarget.set(null);
    this.toast.info('Booking removed', `${target.bookingRef} has been deleted.`);
  }
}
