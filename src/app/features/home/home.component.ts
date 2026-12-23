import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';
import { ModuleNavService } from '../../core/services/module-nav.service';
import { AppModule } from '../../core/services/navigation.config';
import { TmsStoreService } from '../../core/services/tms-store.service';
import { formatCurrency } from '../../core/utils/formatters';
import { AppIconComponent, IconName } from '../../shared/components/app-icon/app-icon.component';

interface HomeKpi {
  label: string;
  value: string;
  icon: IconName;
}

@Component({
  selector: 'app-home',
  standalone: true,
  imports: [RouterLink, AppIconComponent],
  templateUrl: './home.component.html',
  styleUrl: './home.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class HomeComponent {
  protected readonly auth = inject(AuthService);
  protected readonly store = inject(TmsStoreService);
  private readonly nav = inject(ModuleNavService);

  protected readonly query = signal<string>('');

  protected readonly greeting = this.buildGreeting();
  protected readonly todayLabel = new Intl.DateTimeFormat('en-GB', {
    weekday: 'long',
    day: 'numeric',
    month: 'long',
    year: 'numeric'
  }).format(new Date());

  protected readonly firstName = computed(
    () => (this.auth.currentUser()?.fullName ?? 'there').split(' ')[0]
  );

  protected readonly modules = computed<AppModule[]>(() => {
    const q = this.query().trim().toLowerCase();
    const all = this.nav.visibleModules();
    if (!q) return all;
    return all.filter(
      (m) =>
        m.label.toLowerCase().includes(q) ||
        m.description.toLowerCase().includes(q) ||
        m.items.some((i) => i.label.toLowerCase().includes(q))
    );
  });

  protected readonly kpis = computed<HomeKpi[]>(() => {
    const list: HomeKpi[] = [];
    if (this.auth.canAccessRoute('/trips')) {
      list.push({ label: 'Active trips', value: String(this.store.activeTripsCount()), icon: 'route' });
    }
    if (this.auth.canAccessRoute('/vehicles')) {
      list.push({
        label: 'Vehicles available',
        value: `${this.store.availableVehiclesCount()} / ${this.store.vehicles().length}`,
        icon: 'truck'
      });
    }
    if (this.auth.canAccessRoute('/finance/invoices')) {
      list.push({
        label: 'Outstanding receivables',
        value: formatCurrency(this.store.outstandingReceivables(), this.store.settings().currency),
        icon: 'wallet'
      });
    }
    if (this.auth.canAccessRoute('/fuel-maintenance')) {
      list.push({
        label: 'Open workshop jobs',
        value: String(this.store.openMaintenanceCount()),
        icon: 'wrench'
      });
    }
    return list;
  });

  /** One live line per module card, so the home page is a status board too. */
  protected statFor(id: AppModule['id']): string {
    switch (id) {
      case 'operations':
        return `${this.store.activeTripsCount()} active · ${this.store.pendingTripsCount()} pending`;
      case 'fleet':
        return `${this.store.availableVehiclesCount()} of ${this.store.vehicles().length} vehicles available`;
      case 'parties':
        return `${this.store.customers().length} customers · ${this.store.vendors().length} vendors`;
      case 'finance':
        return `${this.store.overdueInvoicesCount()} overdue invoices`;
      case 'analytics':
        return `${this.store.fleetUtilizationPct()}% fleet utilisation`;
      case 'admin':
        return this.store.settings().companyName;
    }
  }

  protected matchesQuery(label: string): boolean {
    const q = this.query().trim().toLowerCase();
    return !!q && label.toLowerCase().includes(q);
  }

  private buildGreeting(): string {
    const hour = new Date().getHours();
    if (hour < 12) return 'Good morning';
    if (hour < 17) return 'Good afternoon';
    return 'Good evening';
  }
}
