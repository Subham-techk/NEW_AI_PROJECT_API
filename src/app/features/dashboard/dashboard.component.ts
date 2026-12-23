import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { TripStatus } from '../../core/models/tms.models';
import { AuthService } from '../../core/services/auth.service';
import { TmsStoreService } from '../../core/services/tms-store.service';
import { ToastService } from '../../core/services/toast.service';
import { daysUntil, exportToCsv, formatCurrency } from '../../core/utils/formatters';
import { AppIconComponent } from '../../shared/components/app-icon/app-icon.component';
import { AreaLineChartComponent, SeriesPoint } from '../../shared/components/charts/area-line-chart.component';
import { BarChartComponent, BarDatum } from '../../shared/components/charts/bar-chart.component';
import { DonutChartComponent, DonutSlice } from '../../shared/components/charts/donut-chart.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { StatCardComponent } from '../../shared/components/stat-card/stat-card.component';
import { StatusBadgeComponent } from '../../shared/components/status-badge/status-badge.component';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [
    RouterLink,
    AppIconComponent,
    PageHeaderComponent,
    StatCardComponent,
    StatusBadgeComponent,
    AreaLineChartComponent,
    BarChartComponent,
    DonutChartComponent
  ],
  templateUrl: './dashboard.component.html',
  styleUrl: './dashboard.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class DashboardComponent {
  protected readonly store = inject(TmsStoreService);
  protected readonly auth = inject(AuthService);
  private readonly toast = inject(ToastService);

  protected readonly chartRange = signal<'6M' | '12M'>('6M');

  protected readonly currentUser = this.auth.currentUser;
  protected readonly currentRole = computed(() => this.auth.role() ?? 'Admin');
  protected readonly currency = computed(() => this.store.settings().currency);

  protected readonly roleMetadata = computed(() => {
    const role = this.currentRole();
    switch (role) {
      case 'Dispatcher':
        return {
          eyebrow: 'Dispatcher Operations Desk',
          title: 'Dispatch & Fleet Allocation',
          subtitle: 'Assign tractors to pending freight bookings and track live corridor transit.'
        };
      case 'Accountant':
        return {
          eyebrow: 'Financial Controller Hub',
          title: 'Revenue, Ledger & Receivables',
          subtitle: 'Monitor cashflow margins, operating cost centers, and pending customer invoices.'
        };
      case 'Driver':
        return {
          eyebrow: 'Driver Portal',
          title: 'My Trips & Assigned Equipment',
          subtitle: 'Review your scheduled hauls, update transit status, and check unit compliance.'
        };
      default:
        return {
          eyebrow: 'Executive Control Tower',
          title: 'Dashboard & Analytics',
          subtitle: 'Real-time overview of active dispatches, fleet readiness, and operating margins.'
        };
    }
  });

  // Shared & Admin / Accountant Analytics
  protected readonly revenueTrend = computed<SeriesPoint[]>(() => {
    const base6M: SeriesPoint[] = [
      { label: 'Jul', primary: 38400, secondary: 26200 },
      { label: 'Aug', primary: 42100, secondary: 27900 },
      { label: 'Sep', primary: 44800, secondary: 29100 },
      { label: 'Oct', primary: 49200, secondary: 31400 },
      { label: 'Nov', primary: 52600, secondary: 33200 },
      {
        label: 'Dec',
        primary: Math.max(22954, Math.round(this.store.totalIncome() * 2.4)),
        secondary: Math.max(13763, Math.round(this.store.totalExpenses() * 2.1))
      }
    ];
    if (this.chartRange() === '6M') return base6M;
    return [
      { label: 'Jan', primary: 31200, secondary: 22400 },
      { label: 'Feb', primary: 33400, secondary: 23800 },
      { label: 'Mar', primary: 35900, secondary: 24900 },
      { label: 'Apr', primary: 37200, secondary: 25600 },
      { label: 'May', primary: 39100, secondary: 26100 },
      { label: 'Jun', primary: 40500, secondary: 27000 },
      ...base6M
    ];
  });

  protected readonly fleetDonutSlices = computed<DonutSlice[]>(() => {
    const list = this.store.vehicles();
    const count = (status: string) => list.filter((v) => v.status === status).length;
    return [
      { label: 'On Trip', value: count('On Trip'), color: '#38a3d1' },
      { label: 'Available', value: count('Available'), color: '#10b981' },
      { label: 'Maintenance', value: count('Maintenance'), color: '#f59e0b' },
      { label: 'Out of Service', value: count('Out of Service'), color: '#a9aaa6' }
    ].filter((s) => s.value > 0);
  });

  protected readonly expenseDonutSlices = computed<DonutSlice[]>(() => {
    const palette = ['#128277', '#e0bb62', '#7cc4bd', '#e79a7b', '#cfc9bd'];
    const totals = new Map<string, number>();
    for (const e of this.store.ledgerEntries()) {
      if (e.type === 'Expense') {
        totals.set(e.category, (totals.get(e.category) ?? 0) + e.amount);
      }
    }
    return Array.from(totals.entries()).map(([label, value], idx) => ({
      label,
      value: Math.round(value),
      color: palette[idx % palette.length]
    }));
  });

  protected readonly weeklyTripsData: BarDatum[] = [
    { label: 'Mon', value: 14, secondaryValue: 16 },
    { label: 'Tue', value: 18, secondaryValue: 17 },
    { label: 'Wed', value: 15, secondaryValue: 16 },
    { label: 'Thu', value: 21, secondaryValue: 19 },
    { label: 'Fri', value: 19, secondaryValue: 18 },
    { label: 'Sat', value: 11, secondaryValue: 12 },
    { label: 'Sun', value: 8, secondaryValue: 10 }
  ];

  // Role-filtered datasets
  protected readonly recentTrips = computed(() => this.store.trips().slice(0, 5));
  protected readonly pendingDispatchTrips = computed(() =>
    this.store.trips().filter((t) => t.status === 'Pending' || t.status === 'Assigned')
  );
  protected readonly readyVehicles = computed(() =>
    this.store.vehicles().filter((v) => v.status === 'Available')
  );
  protected readonly availableDrivers = computed(() =>
    this.store.drivers().filter((d) => d.status === 'Available')
  );
  protected readonly openInvoices = computed(() =>
    this.store.invoices().filter((i) => i.status !== 'Paid')
  );
  protected readonly recentLedger = computed(() => this.store.ledgerEntries().slice(0, 5));

  protected readonly operatingMarginPct = computed(() => {
    const inc = this.store.totalIncome();
    return inc ? Math.round((this.store.netOperatingProfit() / inc) * 100) : 0;
  });

  // Driver Portal Computeds
  protected readonly activeDriverProfile = computed(() => {
    const linkedId = this.currentUser()?.linkedDriverId;
    return (
      this.store.drivers().find((d) => d.id === linkedId) ??
      this.store.drivers()[0]
    );
  });

  protected readonly driverAssignedVehicle = computed(() => {
    const drv = this.activeDriverProfile();
    if (!drv?.assignedVehicleId) return this.store.vehicles()[0];
    return this.store.vehicles().find((v) => v.id === drv.assignedVehicleId) ?? this.store.vehicles()[0];
  });

  protected readonly driverTrips = computed(() => {
    const drv = this.activeDriverProfile();
    if (!drv) return [];
    return this.store.trips().filter((t) => t.driverId === drv.id);
  });

  protected readonly driverActiveTripsCount = computed(
    () => this.driverTrips().filter((t) => t.status === 'In Transit' || t.status === 'Assigned').length
  );

  protected readonly driverFuelLogs = computed(() => {
    const drv = this.activeDriverProfile();
    if (!drv) return [];
    return this.store.fuelLogs().filter((f) => f.driverId === drv.id);
  });

  protected readonly smartInsights = computed(() => {
    const role = this.currentRole();
    if (role === 'Dispatcher') {
      return [
        { label: `${this.store.pendingTripsCount()} booking(s) need tractor assignment`, route: '/trips', tone: 'warn' },
        { label: `${this.readyVehicles().length} ready units in yard`, route: '/fleet', tone: 'ok' },
        { label: `${this.availableDrivers().length} drivers available for dispatch`, route: '/drivers', tone: 'info' }
      ];
    }
    if (role === 'Accountant') {
      return [
        { label: `${this.store.overdueInvoicesCount()} overdue invoice(s) awaiting follow-up`, route: '/finance/invoices', tone: 'warn' },
        { label: `${this.operatingMarginPct()}% operating margin this cycle`, route: '/finance/ledger', tone: 'ok' },
        { label: `${this.money(this.store.outstandingReceivables())} total AR open`, route: '/reports', tone: 'info' }
      ];
    }
    if (role === 'Driver') {
      const drv = this.activeDriverProfile();
      return [
        { label: `${this.driverActiveTripsCount()} active haul(s) on your manifest`, route: '/trips', tone: 'info' },
        { label: `Assigned unit: ${this.driverAssignedVehicle()?.unitNumber ?? 'TRK-101'}`, route: '/vehicles', tone: 'ok' },
        { label: `Safety score ${drv?.safetyScore ?? 98}/100 · CDL active`, route: '/fuel-maintenance', tone: 'ok' }
      ];
    }
    return [
      { label: `${this.store.activeTripsCount()} active dispatches in progress`, route: '/trips', tone: 'info' },
      { label: `${this.store.pendingTripsCount()} pending load(s) awaiting dispatch`, route: '/trips', tone: 'warn' },
      { label: `${this.store.overdueInvoicesCount()} overdue invoice(s) need attention`, route: '/finance/invoices', tone: 'warn' }
    ];
  });

  protected readonly complianceAlerts = computed(() => {
    const threshold = this.store.settings().complianceAlertDays;
    const alerts: { id: string; title: string; detail: string; route: string; urgent: boolean }[] = [];

    for (const v of this.store.vehicles()) {
      const insDays = daysUntil(v.insuranceExpiry);
      const regDays = daysUntil(v.registrationExpiry);
      if (insDays <= threshold) {
        alerts.push({
          id: `${v.id}-ins`,
          title: `${v.unitNumber} Insurance Expiry`,
          detail: insDays <= 0 ? 'Expired' : `Due in ${insDays} days`,
          route: '/fleet',
          urgent: insDays <= 14
        });
      }
      if (regDays <= threshold) {
        alerts.push({
          id: `${v.id}-reg`,
          title: `${v.unitNumber} Registration Renewal`,
          detail: regDays <= 0 ? 'Expired' : `Due in ${regDays} days`,
          route: '/fleet',
          urgent: regDays <= 14
        });
      }
    }

    for (const d of this.store.drivers()) {
      const cdlDays = daysUntil(d.licenseExpiry);
      if (cdlDays <= threshold) {
        alerts.push({
          id: `${d.id}-cdl`,
          title: `${d.fullName} CDL Renewal`,
          detail: cdlDays <= 0 ? 'Expired' : `Expires in ${cdlDays} days`,
          route: '/drivers',
          urgent: cdlDays <= 14
        });
      }
    }

    if (this.store.overdueInvoicesCount() > 0) {
      alerts.unshift({
        id: 'inv-overdue',
        title: `${this.store.overdueInvoicesCount()} Overdue Customer Invoice(s)`,
        detail: 'Follow up with billing contact',
        route: '/finance/invoices',
        urgent: true
      });
    }

    return alerts.slice(0, 5);
  });

  protected money(val: number): string {
    return formatCurrency(val, this.currency());
  }

  protected updateDriverTripStatus(tripId: string, bookingRef: string, nextStatus: TripStatus): void {
    this.store.updateTripStatus(tripId, nextStatus);
    this.toast.success('Trip updated', `${bookingRef} status changed to ${nextStatus}.`);
  }

  protected exportSnapshot(): void {
    exportToCsv(
      'meridian-tms-trips-snapshot.csv',
      ['Booking Ref', 'Customer', 'Origin', 'Destination', 'Vehicle', 'Driver', 'Rate', 'Status'],
      this.store.trips().map((t) => [
        t.bookingRef,
        t.customerName,
        t.origin,
        t.destination,
        t.vehicleUnit ?? 'Unassigned',
        t.driverName ?? 'Unassigned',
        t.freightRate,
        t.status
      ])
    );
    this.toast.success('Snapshot exported', 'Trips operational CSV downloaded.');
  }
}
