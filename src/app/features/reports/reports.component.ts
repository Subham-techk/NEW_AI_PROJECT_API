import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { TmsStoreService } from '../../core/services/tms-store.service';
import { ToastService } from '../../core/services/toast.service';
import { exportToCsv, formatCurrency } from '../../core/utils/formatters';
import { AppIconComponent } from '../../shared/components/app-icon/app-icon.component';
import { BarChartComponent, BarDatum } from '../../shared/components/charts/bar-chart.component';
import { DonutChartComponent, DonutSlice } from '../../shared/components/charts/donut-chart.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { StatCardComponent } from '../../shared/components/stat-card/stat-card.component';
import { StatusBadgeComponent } from '../../shared/components/status-badge/status-badge.component';

type ReportTab = 'fleet' | 'routes' | 'drivers' | 'aging';

@Component({
  selector: 'app-reports',
  standalone: true,
  imports: [
    AppIconComponent,
    PageHeaderComponent,
    StatCardComponent,
    StatusBadgeComponent,
    BarChartComponent,
    DonutChartComponent
  ],
  templateUrl: './reports.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class ReportsComponent {
  protected readonly store = inject(TmsStoreService);
  private readonly toast = inject(ToastService);

  protected readonly activeReport = signal<ReportTab>('fleet');

  protected readonly routeRevenueBars = computed<BarDatum[]>(() =>
    this.store.routes().map((r) => ({
      label: r.routeCode.replace('LN-', ''),
      value: r.baseRate,
      secondaryValue: Math.round(r.distanceKm * 1.45)
    }))
  );

  protected readonly driverScoreBars = computed<BarDatum[]>(() =>
    this.store.drivers().slice(0, 7).map((d) => ({
      label: d.fullName.split(' ')[0],
      value: d.safetyScore,
      secondaryValue: Math.round(d.onTimeRate)
    }))
  );

  protected readonly tripStatusSlices = computed<DonutSlice[]>(() => {
    const trips = this.store.trips();
    const count = (s: string) => trips.filter((t) => t.status === s).length;
    return [
      { label: 'Delivered', value: count('Delivered'), color: '#10b981' },
      { label: 'In Transit', value: count('In Transit'), color: '#38a3d1' },
      { label: 'Assigned', value: count('Assigned'), color: '#8fd0ea' },
      { label: 'Pending', value: count('Pending'), color: '#f59e0b' },
      { label: 'Cancelled', value: count('Cancelled'), color: '#a9aaa6' }
    ].filter((s) => s.value > 0);
  });

  protected readonly fleetSummaryRows = computed(() =>
    this.store.vehicles().map((v) => {
      const fuelCost = this.store
        .fuelLogs()
        .filter((f) => f.vehicleId === v.id)
        .reduce((s, f) => s + f.totalCost, 0);
      const maintCost = this.store
        .maintenanceRecords()
        .filter((m) => m.vehicleId === v.id)
        .reduce((s, m) => s + m.estimatedCost, 0);
      const tripCount = this.store.trips().filter((t) => t.vehicleId === v.id).length;
      return {
        unit: v.unitNumber,
        model: `${v.make} ${v.model}`,
        odometer: v.odometerKm,
        tripCount,
        fuelCost,
        maintCost,
        totalCost: fuelCost + maintCost,
        status: v.status
      };
    })
  );

  protected readonly routeProfitRows = computed(() =>
    this.store.routes().map((r) => {
      const matchingTrips = this.store.trips().filter((t) => t.routeId === r.id);
      const billed = matchingTrips.reduce((s, t) => s + t.freightRate, 0);
      const ratePerKm = r.distanceKm ? Number((r.baseRate / r.distanceKm).toFixed(2)) : 0;
      return {
        code: r.routeCode,
        corridor: `${r.originName} → ${r.destinationName}`,
        distanceKm: r.distanceKm,
        trips: matchingTrips.length,
        baseRate: r.baseRate,
        ratePerKm,
        totalBilled: billed
      };
    })
  );

  protected readonly totalDistanceKm = computed(() =>
    this.store.trips().reduce((s, t) => s + t.distanceKm, 0)
  );

  protected readonly avgFreightPerTrip = computed(() => {
    const list = this.store.trips().filter((t) => t.status !== 'Cancelled');
    if (!list.length) return 0;
    return Math.round(list.reduce((s, t) => s + t.freightRate, 0) / list.length);
  });

  protected money(val: number): string {
    return formatCurrency(val, this.store.settings().currency);
  }

  protected exportCurrentReport(): void {
    const tab = this.activeReport();
    if (tab === 'fleet') {
      exportToCsv(
        'fleet-cost-report.csv',
        ['Unit', 'Model', 'Odometer (km)', 'Trips', 'Fuel Cost', 'Maintenance Cost', 'Total Cost', 'Status'],
        this.fleetSummaryRows().map((r) => [
          r.unit,
          r.model,
          r.odometer,
          r.tripCount,
          r.fuelCost,
          r.maintCost,
          r.totalCost,
          r.status
        ])
      );
    } else if (tab === 'routes') {
      exportToCsv(
        'route-profitability-report.csv',
        ['Code', 'Corridor', 'Distance (km)', 'Trips', 'Base Rate', 'Rate/km', 'Total Billed'],
        this.routeProfitRows().map((r) => [
          r.code,
          r.corridor,
          r.distanceKm,
          r.trips,
          r.baseRate,
          r.ratePerKm,
          r.totalBilled
        ])
      );
    } else if (tab === 'drivers') {
      exportToCsv(
        'driver-performance-report.csv',
        ['Employee Code', 'Name', 'CDL Class', 'Trips', 'Safety Score', 'On-Time %', 'Status'],
        this.store.drivers().map((d) => [
          d.employeeCode,
          d.fullName,
          d.licenseClass,
          d.totalTrips,
          d.safetyScore,
          d.onTimeRate,
          d.status
        ])
      );
    } else {
      exportToCsv(
        'ar-aging-report.csv',
        ['Invoice #', 'Customer', 'Issue Date', 'Due Date', 'Total', 'Paid', 'Balance', 'Status'],
        this.store.invoices().map((i) => [
          i.invoiceNumber,
          i.customerName,
          i.issueDate,
          i.dueDate,
          i.totalAmount,
          i.paidAmount,
          Math.max(0, i.totalAmount - i.paidAmount),
          i.status
        ])
      );
    }
    this.toast.success('Report exported', 'CSV report generated and downloaded.');
  }
}
