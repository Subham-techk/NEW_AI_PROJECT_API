import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { Vehicle, VehicleStatus } from '../../core/models/tms.models';
import { TmsStoreService } from '../../core/services/tms-store.service';
import { ToastService } from '../../core/services/toast.service';
import { daysUntil } from '../../core/utils/formatters';
import { ModalDrawerComponent } from '../../shared/components/modal-drawer/modal-drawer.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { SearchableSelectComponent, SelectOption } from '../../shared/components/searchable-select/searchable-select.component';
import { StatCardComponent } from '../../shared/components/stat-card/stat-card.component';
import { StatusBadgeComponent } from '../../shared/components/status-badge/status-badge.component';

@Component({
  selector: 'app-fleet',
  standalone: true,
  imports: [
    ReactiveFormsModule,
    PageHeaderComponent,
    StatCardComponent,
    StatusBadgeComponent,
    ModalDrawerComponent,
    SearchableSelectComponent
  ],
  templateUrl: './fleet.component.html',
  styleUrl: './fleet.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class FleetComponent {
  protected readonly store = inject(TmsStoreService);
  private readonly fb = inject(FormBuilder);
  private readonly toast = inject(ToastService);

  protected readonly statusFilter = signal<'All' | VehicleStatus>('All');
  protected readonly assignTarget = signal<Vehicle | null>(null);

  protected readonly driverOptions = computed<SelectOption[]>(() => [
    { value: '', label: '-- Unassigned --' },
    ...this.store.drivers().map((d) => ({
      value: d.id,
      label: d.fullName,
      sublabel: `${d.licenseClass} · ${d.status}`
    }))
  ]);

  protected readonly pairForm = this.fb.nonNullable.group({
    driverId: ['']
  });

  protected readonly filteredFleet = computed(() => {
    const status = this.statusFilter();
    return this.store.vehicles().filter((v) => status === 'All' || v.status === status);
  });

  protected readonly serviceDueCount = computed(
    () =>
      this.store.vehicles().filter((v) => v.nextServiceKm - v.odometerKm <= 5000).length
  );

  protected readonly expiringDocsCount = computed(() => {
    const threshold = this.store.settings().complianceAlertDays;
    return this.store
      .vehicles()
      .filter((v) => daysUntil(v.insuranceExpiry) <= threshold || daysUntil(v.registrationExpiry) <= threshold)
      .length;
  });

  protected driverName(driverId?: string): string {
    if (!driverId) return 'Unassigned';
    return this.store.drivers().find((d) => d.id === driverId)?.fullName ?? 'Unassigned';
  }

  protected serviceProgressPct(v: Vehicle): number {
    const remaining = Math.max(0, v.nextServiceKm - v.odometerKm);
    const interval = 20000;
    const used = Math.min(interval, Math.max(0, interval - remaining));
    return Math.round((used / interval) * 100);
  }

  protected daysRemaining(iso: string): number {
    return daysUntil(iso);
  }

  protected openAssignModal(vehicle: Vehicle): void {
    this.assignTarget.set(vehicle);
    this.pairForm.reset({ driverId: vehicle.assignedDriverId ?? '' });
  }

  protected savePairing(): void {
    const target = this.assignTarget();
    if (!target) return;
    const driverId = this.pairForm.controls.driverId.value || undefined;
    this.store.assignDriverToVehicle(target.id, driverId);
    this.assignTarget.set(null);
    this.toast.success(
      'Fleet pairing updated',
      driverId
        ? `${this.driverName(driverId)} assigned to ${target.unitNumber}.`
        : `${target.unitNumber} set to unassigned.`
    );
  }
}
