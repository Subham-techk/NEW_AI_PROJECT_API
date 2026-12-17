import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { LocationNode, LocationType, TransportRoute } from '../../core/models/tms.models';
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
  selector: 'app-routes-locations',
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
  templateUrl: './routes-locations.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class RoutesLocationsComponent {
  protected readonly store = inject(TmsStoreService);
  private readonly fb = inject(FormBuilder);
  private readonly toast = inject(ToastService);

  protected readonly activeTab = signal<'routes' | 'locations'>('routes');
  protected readonly searchTerm = signal<string>('');

  protected readonly routeDrawerOpen = signal<boolean>(false);
  protected readonly editingRouteId = signal<string | null>(null);
  protected readonly locationDrawerOpen = signal<boolean>(false);
  protected readonly editingLocationId = signal<string | null>(null);
  protected readonly deleteRouteTarget = signal<TransportRoute | null>(null);
  protected readonly deleteLocationTarget = signal<LocationNode | null>(null);

  protected readonly routeStatusOptions: SelectOption[] = [
    { value: 'Active', label: 'Active' },
    { value: 'Seasonal', label: 'Seasonal' },
    { value: 'Inactive', label: 'Inactive' }
  ];

  protected readonly locationTypeOptions: SelectOption[] = [
    { value: 'Hub', label: 'Hub' },
    { value: 'Distribution Center', label: 'Distribution Center' },
    { value: 'Warehouse', label: 'Warehouse' },
    { value: 'Port', label: 'Port' },
    { value: 'Client Yard', label: 'Client Yard' }
  ];

  protected readonly locationStatusOptions: SelectOption[] = [
    { value: 'Active', label: 'Active' },
    { value: 'Inactive', label: 'Inactive' }
  ];

  protected readonly locationOptions = computed<SelectOption[]>(() =>
    this.store.locations().map((l) => ({
      value: l.id,
      label: `${l.city}, ${l.state} (${l.code})`,
      sublabel: `${l.name} · ${l.type}`
    }))
  );

  protected readonly routeColumns: TableColumn<TransportRoute>[] = [
    { key: 'routeCode', label: 'Corridor', sortable: true },
    { key: 'lane', label: 'Origin → Destination', sortable: true, valueFn: (r) => r.originName },
    { key: 'distanceKm', label: 'Distance & Time', sortable: true },
    { key: 'baseRate', label: 'Base Rate', sortable: true, align: 'right' },
    { key: 'status', label: 'Status', sortable: true },
    { key: 'actions', label: 'Actions', align: 'right' }
  ];

  protected readonly locationColumns: TableColumn<LocationNode>[] = [
    { key: 'code', label: 'Facility', sortable: true },
    { key: 'type', label: 'Type', sortable: true },
    { key: 'city', label: 'City & Address', sortable: true },
    { key: 'dockCount', label: 'Docks & Hours', sortable: true },
    { key: 'status', label: 'Status', sortable: true },
    { key: 'actions', label: 'Actions', align: 'right' }
  ];

  protected readonly routeForm = this.fb.nonNullable.group({
    routeCode: ['', [Validators.required, Validators.minLength(3)]],
    name: ['', [Validators.required, Validators.minLength(3)]],
    originId: ['', Validators.required],
    destinationId: ['', Validators.required],
    distanceKm: [500, [Validators.required, Validators.min(10)]],
    estimatedHours: [7, [Validators.required, Validators.min(0.5)]],
    baseRate: [1400, [Validators.required, Validators.min(50)]],
    tollEstimate: [50, [Validators.required, Validators.min(0)]],
    waypointsText: [''],
    status: ['Active' as TransportRoute['status'], Validators.required]
  });

  protected readonly locationForm = this.fb.nonNullable.group({
    code: ['', [Validators.required, Validators.minLength(3)]],
    name: ['', [Validators.required, Validators.minLength(3)]],
    type: ['Hub' as LocationType, Validators.required],
    city: ['', Validators.required],
    state: ['', [Validators.required, Validators.minLength(2)]],
    address: ['', Validators.required],
    dockCount: [12, [Validators.required, Validators.min(1)]],
    operatingHours: ['06:00 - 22:00', Validators.required],
    status: ['Active' as LocationNode['status'], Validators.required]
  });

  protected readonly filteredRoutes = computed(() => {
    const q = this.searchTerm().trim().toLowerCase();
    return this.store.routes().filter((r) => {
      if (!q) return true;
      return (
        r.routeCode.toLowerCase().includes(q) ||
        r.name.toLowerCase().includes(q) ||
        r.originName.toLowerCase().includes(q) ||
        r.destinationName.toLowerCase().includes(q)
      );
    });
  });

  protected readonly filteredLocations = computed(() => {
    const q = this.searchTerm().trim().toLowerCase();
    return this.store.locations().filter((l) => {
      if (!q) return true;
      return (
        l.code.toLowerCase().includes(q) ||
        l.name.toLowerCase().includes(q) ||
        l.city.toLowerCase().includes(q) ||
        l.type.toLowerCase().includes(q)
      );
    });
  });

  protected readonly totalDocks = computed(() =>
    this.store.locations().reduce((sum, l) => sum + l.dockCount, 0)
  );

  protected readonly avgRouteDistance = computed(() => {
    const list = this.store.routes();
    if (!list.length) return 0;
    return Math.round(list.reduce((s, r) => s + r.distanceKm, 0) / list.length);
  });

  protected money(val: number): string {
    return formatCurrency(val, this.store.settings().currency);
  }

  protected openCreateModal(): void {
    if (this.activeTab() === 'routes') {
      this.openCreateRoute();
    } else {
      this.openCreateLocation();
    }
  }

  protected openCreateRoute(): void {
    this.editingRouteId.set(null);
    const locs = this.store.locations();
    this.routeForm.reset({
      routeCode: `LN-${Math.floor(100 + Math.random() * 899)}`,
      name: '',
      originId: locs[0]?.id ?? '',
      destinationId: locs[1]?.id ?? locs[0]?.id ?? '',
      distanceKm: 620,
      estimatedHours: 8.5,
      baseRate: 1650,
      tollEstimate: 65,
      waypointsText: '',
      status: 'Active'
    });
    this.routeDrawerOpen.set(true);
  }

  protected openEditRoute(route: TransportRoute): void {
    this.editingRouteId.set(route.id);
    this.routeForm.reset({
      routeCode: route.routeCode,
      name: route.name,
      originId: route.originId,
      destinationId: route.destinationId,
      distanceKm: route.distanceKm,
      estimatedHours: route.estimatedHours,
      baseRate: route.baseRate,
      tollEstimate: route.tollEstimate,
      waypointsText: route.waypoints.join(', '),
      status: route.status
    });
    this.routeDrawerOpen.set(true);
  }

  protected saveRoute(): void {
    if (this.routeForm.invalid) {
      this.routeForm.markAllAsTouched();
      return;
    }
    const raw = this.routeForm.getRawValue();
    const origin = this.store.locations().find((l) => l.id === raw.originId);
    const dest = this.store.locations().find((l) => l.id === raw.destinationId);

    this.store.saveRoute(
      {
        routeCode: raw.routeCode,
        name: raw.name,
        originId: raw.originId,
        originName: origin ? `${origin.city}, ${origin.state}` : 'Origin',
        destinationId: raw.destinationId,
        destinationName: dest ? `${dest.city}, ${dest.state}` : 'Destination',
        distanceKm: Number(raw.distanceKm),
        estimatedHours: Number(raw.estimatedHours),
        baseRate: Number(raw.baseRate),
        tollEstimate: Number(raw.tollEstimate),
        waypoints: raw.waypointsText
          .split(',')
          .map((w) => w.trim())
          .filter(Boolean),
        status: raw.status
      },
      this.editingRouteId() ?? undefined
    );
    this.routeDrawerOpen.set(false);
    this.toast.success(this.editingRouteId() ? 'Route updated' : 'Route created', `${raw.routeCode} saved.`);
  }

  protected openCreateLocation(): void {
    this.editingLocationId.set(null);
    this.locationForm.reset({
      code: `HUB-${Math.floor(10 + Math.random() * 89)}`,
      name: '',
      type: 'Hub',
      city: '',
      state: '',
      address: '',
      dockCount: 16,
      operatingHours: '24/7 Operations',
      status: 'Active'
    });
    this.locationDrawerOpen.set(true);
  }

  protected openEditLocation(loc: LocationNode): void {
    this.editingLocationId.set(loc.id);
    this.locationForm.reset({
      code: loc.code,
      name: loc.name,
      type: loc.type,
      city: loc.city,
      state: loc.state,
      address: loc.address,
      dockCount: loc.dockCount,
      operatingHours: loc.operatingHours,
      status: loc.status
    });
    this.locationDrawerOpen.set(true);
  }

  protected saveLocation(): void {
    if (this.locationForm.invalid) {
      this.locationForm.markAllAsTouched();
      return;
    }
    const raw = this.locationForm.getRawValue();
    this.store.saveLocation(
      {
        ...raw,
        dockCount: Number(raw.dockCount)
      },
      this.editingLocationId() ?? undefined
    );
    this.locationDrawerOpen.set(false);
    this.toast.success(this.editingLocationId() ? 'Location updated' : 'Location created', `${raw.name} saved.`);
  }

  protected confirmDeleteRoute(): void {
    const target = this.deleteRouteTarget();
    if (!target) return;
    this.store.deleteRoute(target.id);
    this.deleteRouteTarget.set(null);
    this.toast.info('Route deleted', `${target.routeCode} removed.`);
  }

  protected confirmDeleteLocation(): void {
    const target = this.deleteLocationTarget();
    if (!target) return;
    this.store.deleteLocation(target.id);
    this.deleteLocationTarget.set(null);
    this.toast.info('Location deleted', `${target.name} removed.`);
  }
}
