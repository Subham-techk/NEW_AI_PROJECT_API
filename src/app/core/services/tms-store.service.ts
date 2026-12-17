import { Injectable, computed, effect, signal } from '@angular/core';
import {
  AppNotification,
  Driver,
  FuelLog,
  Invoice,
  InvoiceStatus,
  LedgerEntry,
  LocationNode,
  MaintenanceRecord,
  Party,
  SystemSettings,
  TransportRoute,
  Trip,
  TripStatus,
  Vehicle
} from '../models/tms.models';
import { generateId } from '../utils/formatters';

interface TmsPersistedState {
  vehicles: Vehicle[];
  drivers: Driver[];
  parties: Party[];
  locations: LocationNode[];
  routes: TransportRoute[];
  trips: Trip[];
  fuelLogs: FuelLog[];
  maintenanceRecords: MaintenanceRecord[];
  ledgerEntries: LedgerEntry[];
  invoices: Invoice[];
  notifications: AppNotification[];
  settings: SystemSettings;
}

const STORAGE_KEY = 'meridian_tms_erp_state_v1';

@Injectable({ providedIn: 'root' })
export class TmsStoreService {
  private readonly initialState = this.loadInitialState();

  readonly vehicles = signal<Vehicle[]>(this.initialState.vehicles);
  readonly drivers = signal<Driver[]>(this.initialState.drivers);
  readonly parties = signal<Party[]>(this.initialState.parties);
  readonly locations = signal<LocationNode[]>(this.initialState.locations);
  readonly routes = signal<TransportRoute[]>(this.initialState.routes);
  readonly trips = signal<Trip[]>(this.initialState.trips);
  readonly fuelLogs = signal<FuelLog[]>(this.initialState.fuelLogs);
  readonly maintenanceRecords = signal<MaintenanceRecord[]>(this.initialState.maintenanceRecords);
  readonly ledgerEntries = signal<LedgerEntry[]>(this.initialState.ledgerEntries);
  readonly invoices = signal<Invoice[]>(this.initialState.invoices);
  readonly notifications = signal<AppNotification[]>(this.initialState.notifications);
  readonly settings = signal<SystemSettings>(this.initialState.settings);

  // Derived Operational & Financial KPIs
  readonly unreadNotificationsCount = computed(
    () => this.notifications().filter((n) => !n.read).length
  );

  readonly customers = computed(() => this.parties().filter((p) => p.kind === 'Customer'));
  readonly vendors = computed(() => this.parties().filter((p) => p.kind === 'Vendor'));

  readonly activeTripsCount = computed(
    () => this.trips().filter((t) => t.status === 'In Transit' || t.status === 'Assigned').length
  );

  readonly pendingTripsCount = computed(
    () => this.trips().filter((t) => t.status === 'Pending').length
  );

  readonly deliveredTripsCount = computed(
    () => this.trips().filter((t) => t.status === 'Delivered').length
  );

  readonly availableVehiclesCount = computed(
    () => this.vehicles().filter((v) => v.status === 'Available').length
  );

  readonly fleetUtilizationPct = computed(() => {
    const total = this.vehicles().length;
    if (!total) return 0;
    const active = this.vehicles().filter((v) => v.status === 'On Trip').length;
    return Math.round((active / total) * 100);
  });

  readonly totalIncome = computed(() =>
    this.ledgerEntries()
      .filter((e) => e.type === 'Income')
      .reduce((sum, e) => sum + e.amount, 0)
  );

  readonly totalExpenses = computed(() =>
    this.ledgerEntries()
      .filter((e) => e.type === 'Expense')
      .reduce((sum, e) => sum + e.amount, 0)
  );

  readonly netOperatingProfit = computed(() => this.totalIncome() - this.totalExpenses());

  readonly outstandingReceivables = computed(() =>
    this.invoices()
      .filter((i) => i.status !== 'Paid' && i.status !== 'Draft')
      .reduce((sum, i) => sum + Math.max(0, i.totalAmount - i.paidAmount), 0)
  );

  readonly overdueInvoicesCount = computed(
    () => this.invoices().filter((i) => i.status === 'Overdue').length
  );

  readonly totalFuelSpend = computed(() =>
    this.fuelLogs().reduce((sum, f) => sum + f.totalCost, 0)
  );

  readonly openMaintenanceCount = computed(
    () => this.maintenanceRecords().filter((m) => m.status !== 'Completed').length
  );

  constructor() {
    effect(() => {
      const snapshot: TmsPersistedState = {
        vehicles: this.vehicles(),
        drivers: this.drivers(),
        parties: this.parties(),
        locations: this.locations(),
        routes: this.routes(),
        trips: this.trips(),
        fuelLogs: this.fuelLogs(),
        maintenanceRecords: this.maintenanceRecords(),
        ledgerEntries: this.ledgerEntries(),
        invoices: this.invoices(),
        notifications: this.notifications(),
        settings: this.settings()
      };
      try {
        localStorage.setItem(STORAGE_KEY, JSON.stringify(snapshot));
      } catch {
        // Ignore storage quota errors in restricted browsers
      }
    });
  }

  // Vehicles CRUD
  saveVehicle(payload: Omit<Vehicle, 'id'>, existingId?: string): Vehicle {
    if (existingId) {
      let updated!: Vehicle;
      this.vehicles.update((list) =>
        list.map((v) => {
          if (v.id === existingId) {
            updated = { ...v, ...payload, id: existingId };
            return updated;
          }
          return v;
        })
      );
      return updated;
    }
    const created: Vehicle = { ...payload, id: generateId('VEH') };
    this.vehicles.update((list) => [created, ...list]);
    return created;
  }

  deleteVehicle(id: string): void {
    this.vehicles.update((list) => list.filter((v) => v.id !== id));
    this.drivers.update((list) =>
      list.map((d) => (d.assignedVehicleId === id ? { ...d, assignedVehicleId: undefined } : d))
    );
  }

  // Drivers CRUD
  saveDriver(payload: Omit<Driver, 'id'>, existingId?: string): Driver {
    if (existingId) {
      let updated!: Driver;
      this.drivers.update((list) =>
        list.map((d) => {
          if (d.id === existingId) {
            updated = { ...d, ...payload, id: existingId };
            return updated;
          }
          return d;
        })
      );
      return updated;
    }
    const created: Driver = { ...payload, id: generateId('DRV') };
    this.drivers.update((list) => [created, ...list]);
    return created;
  }

  deleteDriver(id: string): void {
    this.drivers.update((list) => list.filter((d) => d.id !== id));
    this.vehicles.update((list) =>
      list.map((v) => (v.assignedDriverId === id ? { ...v, assignedDriverId: undefined } : v))
    );
  }

  assignDriverToVehicle(vehicleId: string, driverId: string | undefined): void {
    this.vehicles.update((list) =>
      list.map((v) => {
        if (v.id === vehicleId) {
          return { ...v, assignedDriverId: driverId };
        }
        if (driverId && v.assignedDriverId === driverId) {
          return { ...v, assignedDriverId: undefined };
        }
        return v;
      })
    );
    this.drivers.update((list) =>
      list.map((d) => {
        if (d.id === driverId) {
          return { ...d, assignedVehicleId: vehicleId };
        }
        if (d.assignedVehicleId === vehicleId) {
          return { ...d, assignedVehicleId: undefined };
        }
        return d;
      })
    );
  }

  // Customers & Vendors CRUD
  saveParty(payload: Omit<Party, 'id'>, existingId?: string): Party {
    if (existingId) {
      let updated!: Party;
      this.parties.update((list) =>
        list.map((p) => {
          if (p.id === existingId) {
            updated = { ...p, ...payload, id: existingId };
            return updated;
          }
          return p;
        })
      );
      return updated;
    }
    const created: Party = { ...payload, id: generateId('PTY') };
    this.parties.update((list) => [created, ...list]);
    return created;
  }

  deleteParty(id: string): void {
    this.parties.update((list) => list.filter((p) => p.id !== id));
  }

  // Locations CRUD
  saveLocation(payload: Omit<LocationNode, 'id'>, existingId?: string): LocationNode {
    if (existingId) {
      let updated!: LocationNode;
      this.locations.update((list) =>
        list.map((l) => {
          if (l.id === existingId) {
            updated = { ...l, ...payload, id: existingId };
            return updated;
          }
          return l;
        })
      );
      return updated;
    }
    const created: LocationNode = { ...payload, id: generateId('LOC') };
    this.locations.update((list) => [created, ...list]);
    return created;
  }

  deleteLocation(id: string): void {
    this.locations.update((list) => list.filter((l) => l.id !== id));
  }

  // Routes CRUD
  saveRoute(payload: Omit<TransportRoute, 'id'>, existingId?: string): TransportRoute {
    if (existingId) {
      let updated!: TransportRoute;
      this.routes.update((list) =>
        list.map((r) => {
          if (r.id === existingId) {
            updated = { ...r, ...payload, id: existingId };
            return updated;
          }
          return r;
        })
      );
      return updated;
    }
    const created: TransportRoute = { ...payload, id: generateId('RTE') };
    this.routes.update((list) => [created, ...list]);
    return created;
  }

  deleteRoute(id: string): void {
    this.routes.update((list) => list.filter((r) => r.id !== id));
  }

  // Trips & Bookings CRUD
  saveTrip(payload: Omit<Trip, 'id'>, existingId?: string): Trip {
    if (existingId) {
      let updated!: Trip;
      this.trips.update((list) =>
        list.map((t) => {
          if (t.id === existingId) {
            updated = { ...t, ...payload, id: existingId };
            return updated;
          }
          return t;
        })
      );
      this.syncAssetStatusFromTrip(updated);
      return updated;
    }
    const created: Trip = { ...payload, id: generateId('TRP') };
    this.trips.update((list) => [created, ...list]);
    this.syncAssetStatusFromTrip(created);
    return created;
  }

  updateTripStatus(id: string, status: TripStatus): void {
    let target: Trip | undefined;
    const progressByStatus: Record<TripStatus, number> = {
      Pending: 10,
      Assigned: 25,
      'In Transit': 65,
      Delivered: 100,
      Cancelled: 0
    };
    this.trips.update((list) =>
      list.map((t) => {
        if (t.id === id) {
          target = { ...t, status, progressPct: progressByStatus[status] };
          return target;
        }
        return t;
      })
    );
    if (target) {
      this.syncAssetStatusFromTrip(target);
    }
  }

  deleteTrip(id: string): void {
    this.trips.update((list) => list.filter((t) => t.id !== id));
  }

  private syncAssetStatusFromTrip(trip: Trip): void {
    if (trip.status === 'In Transit') {
      if (trip.vehicleId) {
        this.vehicles.update((list) =>
          list.map((v) =>
            v.id === trip.vehicleId ? { ...v, status: 'On Trip', currentLocation: `${trip.origin} → ${trip.destination}` } : v
          )
        );
      }
      if (trip.driverId) {
        this.drivers.update((list) =>
          list.map((d) => (d.id === trip.driverId ? { ...d, status: 'On Trip' } : d))
        );
      }
    } else if (trip.status === 'Delivered' || trip.status === 'Cancelled') {
      if (trip.vehicleId) {
        this.vehicles.update((list) =>
          list.map((v) => (v.id === trip.vehicleId && v.status === 'On Trip' ? { ...v, status: 'Available' } : v))
        );
      }
      if (trip.driverId) {
        this.drivers.update((list) =>
          list.map((d) => (d.id === trip.driverId && d.status === 'On Trip' ? { ...d, status: 'Available' } : d))
        );
      }
    }
  }

  // Fuel Logs CRUD
  saveFuelLog(payload: Omit<FuelLog, 'id'>, existingId?: string): FuelLog {
    if (existingId) {
      let updated!: FuelLog;
      this.fuelLogs.update((list) =>
        list.map((f) => {
          if (f.id === existingId) {
            updated = { ...f, ...payload, id: existingId };
            return updated;
          }
          return f;
        })
      );
      return updated;
    }
    const created: FuelLog = { ...payload, id: generateId('FUL') };
    this.fuelLogs.update((list) => [created, ...list]);
    // Also record fuel expense in ledger automatically
    this.saveLedgerEntry({
      reference: `EXP-${created.id.slice(-5)}`,
      date: created.date,
      type: 'Expense',
      category: 'Fuel',
      partyName: created.station,
      description: `Fuel refill for ${created.vehicleUnit} (${created.liters} L)`,
      amount: created.totalCost,
      paymentMethod: 'Fuel Card',
      status: 'Cleared'
    });
    return created;
  }

  deleteFuelLog(id: string): void {
    this.fuelLogs.update((list) => list.filter((f) => f.id !== id));
  }

  // Maintenance CRUD
  saveMaintenanceRecord(payload: Omit<MaintenanceRecord, 'id'>, existingId?: string): MaintenanceRecord {
    if (existingId) {
      let updated!: MaintenanceRecord;
      this.maintenanceRecords.update((list) =>
        list.map((m) => {
          if (m.id === existingId) {
            updated = { ...m, ...payload, id: existingId };
            return updated;
          }
          return m;
        })
      );
      this.syncVehicleFromMaintenance(updated);
      return updated;
    }
    const created: MaintenanceRecord = { ...payload, id: generateId('MNT') };
    this.maintenanceRecords.update((list) => [created, ...list]);
    this.syncVehicleFromMaintenance(created);
    return created;
  }

  deleteMaintenanceRecord(id: string): void {
    this.maintenanceRecords.update((list) => list.filter((m) => m.id !== id));
  }

  private syncVehicleFromMaintenance(record: MaintenanceRecord): void {
    if (record.status === 'In Progress') {
      this.vehicles.update((list) =>
        list.map((v) => (v.id === record.vehicleId ? { ...v, status: 'Maintenance' } : v))
      );
    } else if (record.status === 'Completed') {
      this.vehicles.update((list) =>
        list.map((v) =>
          v.id === record.vehicleId && v.status === 'Maintenance' ? { ...v, status: 'Available' } : v
        )
      );
    }
  }

  // Ledger CRUD
  saveLedgerEntry(payload: Omit<LedgerEntry, 'id'>, existingId?: string): LedgerEntry {
    if (existingId) {
      let updated!: LedgerEntry;
      this.ledgerEntries.update((list) =>
        list.map((e) => {
          if (e.id === existingId) {
            updated = { ...e, ...payload, id: existingId };
            return updated;
          }
          return e;
        })
      );
      return updated;
    }
    const created: LedgerEntry = { ...payload, id: generateId('LDG') };
    this.ledgerEntries.update((list) => [created, ...list]);
    return created;
  }

  deleteLedgerEntry(id: string): void {
    this.ledgerEntries.update((list) => list.filter((e) => e.id !== id));
  }

  // Invoices CRUD & Payment Recording
  saveInvoice(payload: Omit<Invoice, 'id'>, existingId?: string): Invoice {
    if (existingId) {
      let updated!: Invoice;
      this.invoices.update((list) =>
        list.map((inv) => {
          if (inv.id === existingId) {
            updated = { ...inv, ...payload, id: existingId };
            return updated;
          }
          return inv;
        })
      );
      return updated;
    }
    const created: Invoice = { ...payload, id: generateId('INV') };
    this.invoices.update((list) => [created, ...list]);
    return created;
  }

  recordInvoicePayment(invoiceId: string, amount: number, method: LedgerEntry['paymentMethod'], date: string): void {
    let target: Invoice | undefined;
    this.invoices.update((list) =>
      list.map((inv) => {
        if (inv.id !== invoiceId) return inv;
        const newPaid = Math.min(inv.totalAmount, Number((inv.paidAmount + amount).toFixed(2)));
        const status: InvoiceStatus = newPaid >= inv.totalAmount ? 'Paid' : 'Partial';
        target = { ...inv, paidAmount: newPaid, status };
        return target;
      })
    );
    if (target) {
      this.saveLedgerEntry({
        reference: `PMT-${target.invoiceNumber}`,
        date,
        type: 'Income',
        category: 'Freight Billing',
        partyName: target.customerName,
        tripRef: target.tripRef,
        description: `Payment received for ${target.invoiceNumber}`,
        amount,
        paymentMethod: method,
        status: 'Cleared'
      });
    }
  }

  deleteInvoice(id: string): void {
    this.invoices.update((list) => list.filter((inv) => inv.id !== id));
  }

  // Notifications & Settings
  markAllNotificationsRead(): void {
    this.notifications.update((list) => list.map((n) => ({ ...n, read: true })));
  }

  markNotificationRead(id: string): void {
    this.notifications.update((list) => list.map((n) => (n.id === id ? { ...n, read: true } : n)));
  }

  updateSettings(next: SystemSettings): void {
    this.settings.set(next);
  }

  resetDemoData(): void {
    const seed = this.createSeedState();
    this.vehicles.set(seed.vehicles);
    this.drivers.set(seed.drivers);
    this.parties.set(seed.parties);
    this.locations.set(seed.locations);
    this.routes.set(seed.routes);
    this.trips.set(seed.trips);
    this.fuelLogs.set(seed.fuelLogs);
    this.maintenanceRecords.set(seed.maintenanceRecords);
    this.ledgerEntries.set(seed.ledgerEntries);
    this.invoices.set(seed.invoices);
    this.notifications.set(seed.notifications);
    this.settings.set(seed.settings);
  }

  private loadInitialState(): TmsPersistedState {
    try {
      const raw = localStorage.getItem(STORAGE_KEY);
      if (raw) {
        const parsed = JSON.parse(raw) as Partial<TmsPersistedState>;
        if (parsed && Array.isArray(parsed.vehicles) && Array.isArray(parsed.trips)) {
          return { ...this.createSeedState(), ...parsed };
        }
      }
    } catch {
      // Fallback to fresh seed data
    }
    return this.createSeedState();
  }

  private createSeedState(): TmsPersistedState {
    return {
      settings: {
        companyName: 'Meridian Logistics Group',
        companyCode: 'MLG-NORTH-01',
        supportEmail: 'dispatch@meridiantms.io',
        dispatchPhone: '+1 (312) 555-0194',
        headquarters: 'Chicago Central Logistics Hub, IL',
        currency: 'USD',
        distanceUnit: 'km',
        fuelUnit: 'L',
        defaultTaxPct: 8.5,
        autoAssignNotifications: true,
        complianceAlertDays: 30,
        invoicePrefix: 'INV-2026'
      },
      notifications: [
        {
          id: 'N-01',
          title: 'Overdue Invoice Alert',
          message: 'Invoice INV-2026-0102 for Apex Retail Supply is 6 days past due ($4,820).',
          time: '12 min ago',
          severity: 'danger',
          read: false,
          route: '/finance/invoices'
        },
        {
          id: 'N-02',
          title: 'Preventive Maintenance Active',
          message: 'Unit TRK-104 (Volvo VNL 860) entered service bay at Midwest Fleet Works.',
          time: '48 min ago',
          severity: 'warning',
          read: false,
          route: '/fuel-maintenance'
        },
        {
          id: 'N-03',
          title: 'Trip TRP-8841 Delivered',
          message: 'Driver Elena Rostova confirmed POD arrival at Dallas Regional DC.',
          time: '2 hrs ago',
          severity: 'success',
          read: false,
          route: '/trips'
        },
        {
          id: 'N-04',
          title: 'Insurance Renewal Upcoming',
          message: 'Unit TRK-106 policy expires in 19 days. Review compliance docket.',
          time: '5 hrs ago',
          severity: 'info',
          read: true,
          route: '/fleet'
        }
      ],
      vehicles: [
        {
          id: 'VEH-101',
          unitNumber: 'TRK-101',
          vin: '1FUJGLDR5LLKX4921',
          licensePlate: 'IL-8842-FR',
          make: 'Freightliner',
          model: 'Cascadia 126',
          year: 2024,
          type: 'Semi-Truck',
          fuelType: 'Diesel',
          capacityKg: 20500,
          odometerKm: 112450,
          status: 'On Trip',
          assignedDriverId: 'DRV-201',
          currentLocation: 'Chicago → Dallas Corridor',
          insuranceExpiry: '2027-06-30',
          registrationExpiry: '2027-04-15',
          nextServiceKm: 120000
        },
        {
          id: 'VEH-102',
          unitNumber: 'TRK-102',
          vin: '4V4NC9EH5PN318402',
          licensePlate: 'TX-4421-LP',
          make: 'Volvo',
          model: 'VNL 760',
          year: 2023,
          type: 'Reefer',
          fuelType: 'Diesel',
          capacityKg: 19200,
          odometerKm: 148200,
          status: 'On Trip',
          assignedDriverId: 'DRV-202',
          currentLocation: 'Atlanta → Miami I-75',
          insuranceExpiry: '2027-03-20',
          registrationExpiry: '2027-05-01',
          nextServiceKm: 155000
        },
        {
          id: 'VEH-103',
          unitNumber: 'TRK-103',
          vin: '1XKWD49X2PJ481920',
          licensePlate: 'OH-9104-GT',
          make: 'Kenworth',
          model: 'T680 Next Gen',
          year: 2024,
          type: 'Semi-Truck',
          fuelType: 'Diesel',
          capacityKg: 21000,
          odometerKm: 86340,
          status: 'Available',
          assignedDriverId: 'DRV-203',
          currentLocation: 'Columbus Hub Yard B',
          insuranceExpiry: '2027-09-12',
          registrationExpiry: '2027-08-19',
          nextServiceKm: 95000
        },
        {
          id: 'VEH-104',
          unitNumber: 'TRK-104',
          vin: '4V4NC9EJ8NN612094',
          licensePlate: 'IL-3319-KM',
          make: 'Volvo',
          model: 'VNL 860',
          year: 2022,
          type: 'Flatbed',
          fuelType: 'Diesel',
          capacityKg: 22000,
          odometerKm: 204110,
          status: 'Maintenance',
          assignedDriverId: 'DRV-204',
          currentLocation: 'Midwest Fleet Works Bay 3',
          insuranceExpiry: '2027-02-14',
          registrationExpiry: '2027-01-28',
          nextServiceKm: 205000
        },
        {
          id: 'VEH-105',
          unitNumber: 'BOX-205',
          vin: '1FDUF5HT7NDA91032',
          licensePlate: 'GA-7720-BX',
          make: 'Ford',
          model: 'F-650 Box',
          year: 2024,
          type: 'Box Truck',
          fuelType: 'Diesel',
          capacityKg: 8400,
          odometerKm: 54200,
          status: 'Available',
          assignedDriverId: 'DRV-205',
          currentLocation: 'Atlanta South Terminal',
          insuranceExpiry: '2027-11-05',
          registrationExpiry: '2027-10-12',
          nextServiceKm: 60000
        },
        {
          id: 'VEH-106',
          unitNumber: 'TRK-106',
          vin: '3AKJHHDR7MSMV8211',
          licensePlate: 'NJ-5182-CR',
          make: 'Freightliner',
          model: 'eCascadia',
          year: 2025,
          type: 'Semi-Truck',
          fuelType: 'Electric',
          capacityKg: 18500,
          odometerKm: 31800,
          status: 'On Trip',
          assignedDriverId: 'DRV-206',
          currentLocation: 'Newark Port → Philadelphia',
          insuranceExpiry: '2026-12-27',
          registrationExpiry: '2027-06-15',
          nextServiceKm: 40000
        },
        {
          id: 'VEH-107',
          unitNumber: 'VAN-307',
          vin: 'WD4PF0CD8KP192841',
          licensePlate: 'CA-6023-VN',
          make: 'Mercedes-Benz',
          model: 'Sprinter 3500',
          year: 2023,
          type: 'Cargo Van',
          fuelType: 'Diesel',
          capacityKg: 2800,
          odometerKm: 71900,
          status: 'Available',
          assignedDriverId: 'DRV-207',
          currentLocation: 'Los Angeles Metro Dock',
          insuranceExpiry: '2027-07-22',
          registrationExpiry: '2027-07-01',
          nextServiceKm: 80000
        },
        {
          id: 'VEH-108',
          unitNumber: 'TRK-108',
          vin: '1XPBD49X8ND541092',
          licensePlate: 'TX-9021-PT',
          make: 'Peterbilt',
          model: '579 Ultraloft',
          year: 2021,
          type: 'Reefer',
          fuelType: 'Diesel',
          capacityKg: 19800,
          odometerKm: 268400,
          status: 'Out of Service',
          currentLocation: 'Dallas Reserve Yard',
          insuranceExpiry: '2027-01-19',
          registrationExpiry: '2026-12-22',
          nextServiceKm: 270000
        }
      ],
      drivers: [
        {
          id: 'DRV-201',
          employeeCode: 'EMP-0412',
          fullName: 'Marcus Vance',
          phone: '+1 (312) 555-0142',
          email: 'm.vance@meridiantms.io',
          licenseNumber: 'CDL-IL-904821',
          licenseClass: 'Class A',
          licenseExpiry: '2028-04-18',
          hireDate: '2021-03-15',
          status: 'On Trip',
          assignedVehicleId: 'VEH-101',
          homeHub: 'Chicago Central Hub',
          safetyScore: 98,
          onTimeRate: 97.4,
          totalTrips: 312
        },
        {
          id: 'DRV-202',
          employeeCode: 'EMP-0419',
          fullName: 'Elena Rostova',
          phone: '+1 (404) 555-0188',
          email: 'e.rostova@meridiantms.io',
          licenseNumber: 'CDL-GA-772310',
          licenseClass: 'Class A',
          licenseExpiry: '2027-11-30',
          hireDate: '2022-01-10',
          status: 'On Trip',
          assignedVehicleId: 'VEH-102',
          homeHub: 'Atlanta South Terminal',
          safetyScore: 99,
          onTimeRate: 98.8,
          totalTrips: 248
        },
        {
          id: 'DRV-203',
          employeeCode: 'EMP-0425',
          fullName: 'Devon Brooks',
          phone: '+1 (614) 555-0163',
          email: 'd.brooks@meridiantms.io',
          licenseNumber: 'CDL-OH-661204',
          licenseClass: 'Class A',
          licenseExpiry: '2027-08-09',
          hireDate: '2020-07-22',
          status: 'Available',
          assignedVehicleId: 'VEH-103',
          homeHub: 'Columbus Logistics Park',
          safetyScore: 95,
          onTimeRate: 94.9,
          totalTrips: 389
        },
        {
          id: 'DRV-204',
          employeeCode: 'EMP-0431',
          fullName: 'Carlos Mendez',
          phone: '+1 (214) 555-0129',
          email: 'c.mendez@meridiantms.io',
          licenseNumber: 'CDL-TX-519082',
          licenseClass: 'Class A',
          licenseExpiry: '2026-12-29',
          hireDate: '2021-11-02',
          status: 'Off Duty',
          assignedVehicleId: 'VEH-104',
          homeHub: 'Dallas Regional DC',
          safetyScore: 93,
          onTimeRate: 95.2,
          totalTrips: 276
        },
        {
          id: 'DRV-205',
          employeeCode: 'EMP-0440',
          fullName: 'Hannah Kim',
          phone: '+1 (404) 555-0174',
          email: 'h.kim@meridiantms.io',
          licenseNumber: 'CDL-GA-883412',
          licenseClass: 'Class B',
          licenseExpiry: '2028-02-14',
          hireDate: '2023-05-08',
          status: 'Available',
          assignedVehicleId: 'VEH-105',
          homeHub: 'Atlanta South Terminal',
          safetyScore: 97,
          onTimeRate: 96.5,
          totalTrips: 164
        },
        {
          id: 'DRV-206',
          employeeCode: 'EMP-0447',
          fullName: 'Liam O’Connor',
          phone: '+1 (973) 555-0115',
          email: 'l.oconnor@meridiantms.io',
          licenseNumber: 'CDL-NJ-412098',
          licenseClass: 'Class A',
          licenseExpiry: '2028-09-21',
          hireDate: '2023-09-18',
          status: 'On Trip',
          assignedVehicleId: 'VEH-106',
          homeHub: 'Newark Port Terminal',
          safetyScore: 96,
          onTimeRate: 97.1,
          totalTrips: 142
        },
        {
          id: 'DRV-207',
          employeeCode: 'EMP-0453',
          fullName: 'Tariq Al-Mansoor',
          phone: '+1 (310) 555-0190',
          email: 't.almansoor@meridiantms.io',
          licenseNumber: 'CDL-CA-339104',
          licenseClass: 'Class C',
          licenseExpiry: '2027-06-05',
          hireDate: '2024-02-01',
          status: 'Available',
          assignedVehicleId: 'VEH-107',
          homeHub: 'Los Angeles Metro Dock',
          safetyScore: 94,
          onTimeRate: 95.8,
          totalTrips: 98
        },
        {
          id: 'DRV-208',
          employeeCode: 'EMP-0460',
          fullName: 'Nadia Kowalski',
          phone: '+1 (312) 555-0155',
          email: 'n.kowalski@meridiantms.io',
          licenseNumber: 'CDL-IL-712049',
          licenseClass: 'Class A',
          licenseExpiry: '2028-01-12',
          hireDate: '2022-06-14',
          status: 'On Leave',
          homeHub: 'Chicago Central Hub',
          safetyScore: 97,
          onTimeRate: 96.9,
          totalTrips: 215
        }
      ],
      parties: [
        {
          id: 'PTY-301',
          code: 'CUST-1001',
          kind: 'Customer',
          companyName: 'Apex Retail Supply Co.',
          category: 'Retail Distribution',
          contactName: 'Rachel Sterling',
          email: 'ap@apexretailsupply.com',
          phone: '+1 (312) 555-0211',
          city: 'Chicago, IL',
          country: 'USA',
          taxId: 'US-84-2910441',
          paymentTerms: 'Net 30',
          creditLimit: 120000,
          balanceAmount: 14620,
          totalOrders: 86,
          status: 'Active'
        },
        {
          id: 'PTY-302',
          code: 'CUST-1002',
          kind: 'Customer',
          companyName: 'NorthStar Cold Chain',
          category: 'Pharmaceutical & Cold Freight',
          contactName: 'Dr. Julian Meyers',
          email: 'logistics@northstarcold.com',
          phone: '+1 (404) 555-0244',
          city: 'Atlanta, GA',
          country: 'USA',
          taxId: 'US-58-4102938',
          paymentTerms: 'Net 15',
          creditLimit: 180000,
          balanceAmount: 9450,
          totalOrders: 64,
          status: 'Active'
        },
        {
          id: 'PTY-303',
          code: 'CUST-1003',
          kind: 'Customer',
          companyName: 'Vanguard Industrial Steel',
          category: 'Heavy Manufacturing',
          contactName: 'Greg Halvorsen',
          email: 'shipping@vanguardsteel.io',
          phone: '+1 (614) 555-0289',
          city: 'Columbus, OH',
          country: 'USA',
          taxId: 'US-31-8840192',
          paymentTerms: 'Net 45',
          creditLimit: 250000,
          balanceAmount: 22100,
          totalOrders: 52,
          status: 'Active'
        },
        {
          id: 'PTY-304',
          code: 'CUST-1004',
          kind: 'Customer',
          companyName: 'Pacific Horizon Imports',
          category: 'Container & Port Freight',
          contactName: 'Mei-Ling Zhou',
          email: 'ops@pacifichorizon.com',
          phone: '+1 (310) 555-0277',
          city: 'Los Angeles, CA',
          country: 'USA',
          taxId: 'US-95-6612304',
          paymentTerms: 'Net 30',
          creditLimit: 150000,
          balanceAmount: 6300,
          totalOrders: 41,
          status: 'Active'
        },
        {
          id: 'PTY-305',
          code: 'VEND-2001',
          kind: 'Vendor',
          companyName: 'Midwest Fleet Works',
          category: 'Maintenance & Repair',
          contactName: 'Dan Kowalczyk',
          email: 'service@midwestfleetworks.com',
          phone: '+1 (312) 555-0318',
          city: 'Joliet, IL',
          country: 'USA',
          taxId: 'US-36-7491022',
          paymentTerms: 'Net 30',
          creditLimit: 50000,
          balanceAmount: 3420,
          totalOrders: 29,
          status: 'Active'
        },
        {
          id: 'PTY-306',
          code: 'VEND-2002',
          kind: 'Vendor',
          companyName: 'Pilot Petro Network',
          category: 'Fuel & Energy Supplier',
          contactName: 'Sandra Alvarez',
          email: 'fleetbilling@pilotpetro.com',
          phone: '+1 (865) 555-0392',
          city: 'Knoxville, TN',
          country: 'USA',
          taxId: 'US-62-1194028',
          paymentTerms: 'Net 15',
          creditLimit: 90000,
          balanceAmount: 5890,
          totalOrders: 118,
          status: 'Active'
        },
        {
          id: 'PTY-307',
          code: 'VEND-2003',
          kind: 'Vendor',
          companyName: 'Atlas Tire & Alignment',
          category: 'Tires & Chassis',
          contactName: 'Kevin Dorsey',
          email: 'accounts@atlastirepro.com',
          phone: '+1 (214) 555-0351',
          city: 'Dallas, TX',
          country: 'USA',
          taxId: 'US-75-4902184',
          paymentTerms: 'Due on Receipt',
          creditLimit: 35000,
          balanceAmount: 0,
          totalOrders: 19,
          status: 'Active'
        },
        {
          id: 'PTY-308',
          code: 'CUST-1005',
          kind: 'Customer',
          companyName: 'BlueRidge Consumer Goods',
          category: 'E-Commerce Fulfillment',
          contactName: 'Owen Mercer',
          email: 'freight@blueridgegoods.com',
          phone: '+1 (973) 555-0295',
          city: 'Newark, NJ',
          country: 'USA',
          taxId: 'US-22-9104821',
          paymentTerms: 'Net 30',
          creditLimit: 95000,
          balanceAmount: 4200,
          totalOrders: 33,
          status: 'On Hold'
        }
      ],
      locations: [
        {
          id: 'LOC-01',
          code: 'HUB-ORD',
          name: 'Chicago Central Hub',
          type: 'Hub',
          city: 'Chicago',
          state: 'IL',
          address: '4200 W Logistics Pkwy, Chicago, IL 60632',
          dockCount: 28,
          operatingHours: '24/7 Operations',
          status: 'Active'
        },
        {
          id: 'LOC-02',
          code: 'DC-DFW',
          name: 'Dallas Regional DC',
          type: 'Distribution Center',
          city: 'Dallas',
          state: 'TX',
          address: '8901 Intermodal Way, Dallas, TX 75241',
          dockCount: 22,
          operatingHours: '05:00 - 23:00 CST',
          status: 'Active'
        },
        {
          id: 'LOC-03',
          code: 'HUB-ATL',
          name: 'Atlanta South Terminal',
          type: 'Hub',
          city: 'Atlanta',
          state: 'GA',
          address: '1520 Freight Blvd, Forest Park, GA 30297',
          dockCount: 18,
          operatingHours: '24/7 Operations',
          status: 'Active'
        },
        {
          id: 'LOC-04',
          code: 'DC-MIA',
          name: 'Miami Cold Storage Annex',
          type: 'Warehouse',
          city: 'Miami',
          state: 'FL',
          address: '7100 NW Portside Dr, Miami, FL 33166',
          dockCount: 14,
          operatingHours: '06:00 - 22:00 EST',
          status: 'Active'
        },
        {
          id: 'LOC-05',
          code: 'PRT-EWR',
          name: 'Newark Port Terminal',
          type: 'Port',
          city: 'Newark',
          state: 'NJ',
          address: '260 Maritime St, Port Newark, NJ 07114',
          dockCount: 32,
          operatingHours: '24/7 Port Access',
          status: 'Active'
        },
        {
          id: 'LOC-06',
          code: 'DC-PHL',
          name: 'Philadelphia Fulfillment Yard',
          type: 'Client Yard',
          city: 'Philadelphia',
          state: 'PA',
          address: '3300 Riverfront Commerce Rd, Philadelphia, PA 19137',
          dockCount: 12,
          operatingHours: '06:00 - 20:00 EST',
          status: 'Active'
        },
        {
          id: 'LOC-07',
          code: 'HUB-CMH',
          name: 'Columbus Logistics Park',
          type: 'Warehouse',
          city: 'Columbus',
          state: 'OH',
          address: '5440 Rickenbacker Pkwy, Columbus, OH 43217',
          dockCount: 16,
          operatingHours: '05:00 - 22:00 EST',
          status: 'Active'
        },
        {
          id: 'LOC-08',
          code: 'DC-LAX',
          name: 'Los Angeles Metro Dock',
          type: 'Port',
          city: 'Los Angeles',
          state: 'CA',
          address: '1980 Harbor Gateway, Carson, CA 90745',
          dockCount: 24,
          operatingHours: '24/7 Operations',
          status: 'Active'
        }
      ],
      routes: [
        {
          id: 'RTE-01',
          routeCode: 'LN-ORD-DFW',
          name: 'Midwest to Texas Spine',
          originId: 'LOC-01',
          originName: 'Chicago, IL',
          destinationId: 'LOC-02',
          destinationName: 'Dallas, TX',
          distanceKm: 1554,
          estimatedHours: 22.5,
          baseRate: 3450,
          tollEstimate: 145,
          waypoints: ['St. Louis, MO', 'Tulsa, OK'],
          status: 'Active'
        },
        {
          id: 'RTE-02',
          routeCode: 'LN-ATL-MIA',
          name: 'Southeast Cold Corridor',
          originId: 'LOC-03',
          originName: 'Atlanta, GA',
          destinationId: 'LOC-04',
          destinationName: 'Miami, FL',
          distanceKm: 1068,
          estimatedHours: 14.5,
          baseRate: 2890,
          tollEstimate: 92,
          waypoints: ['Macon, GA', 'Orlando, FL'],
          status: 'Active'
        },
        {
          id: 'RTE-03',
          routeCode: 'LN-EWR-PHL',
          name: 'Northeast EV Shuttle',
          originId: 'LOC-05',
          originName: 'Newark, NJ',
          destinationId: 'LOC-06',
          destinationName: 'Philadelphia, PA',
          distanceKm: 142,
          estimatedHours: 2.5,
          baseRate: 780,
          tollEstimate: 48,
          waypoints: ['Trenton, NJ'],
          status: 'Active'
        },
        {
          id: 'RTE-04',
          routeCode: 'LN-CMH-ORD',
          name: 'Great Lakes Industrial Link',
          originId: 'LOC-07',
          originName: 'Columbus, OH',
          destinationId: 'LOC-01',
          destinationName: 'Chicago, IL',
          distanceKm: 572,
          estimatedHours: 7.5,
          baseRate: 1490,
          tollEstimate: 64,
          waypoints: ['Indianapolis, IN'],
          status: 'Active'
        },
        {
          id: 'RTE-05',
          routeCode: 'LN-ORD-ATL',
          name: 'Heartland Southbound Express',
          originId: 'LOC-01',
          originName: 'Chicago, IL',
          destinationId: 'LOC-03',
          destinationName: 'Atlanta, GA',
          distanceKm: 1152,
          estimatedHours: 15.5,
          baseRate: 2640,
          tollEstimate: 85,
          waypoints: ['Louisville, KY', 'Nashville, TN'],
          status: 'Active'
        },
        {
          id: 'RTE-06',
          routeCode: 'LN-LAX-DFW',
          name: 'Sunbelt Intermodal West-South',
          originId: 'LOC-08',
          originName: 'Los Angeles, CA',
          destinationId: 'LOC-02',
          destinationName: 'Dallas, TX',
          distanceKm: 2310,
          estimatedHours: 31,
          baseRate: 4950,
          tollEstimate: 110,
          waypoints: ['Phoenix, AZ', 'El Paso, TX'],
          status: 'Seasonal'
        }
      ],
      trips: [
        {
          id: 'TRP-01',
          bookingRef: 'BK-2026-8845',
          customerId: 'PTY-301',
          customerName: 'Apex Retail Supply Co.',
          routeId: 'RTE-01',
          origin: 'Chicago, IL',
          destination: 'Dallas, TX',
          vehicleId: 'VEH-101',
          vehicleUnit: 'TRK-101',
          driverId: 'DRV-201',
          driverName: 'Marcus Vance',
          cargoDescription: 'Palletized Consumer Electronics (34 Pallets)',
          weightKg: 16800,
          distanceKm: 1554,
          pickupDate: '2026-12-07',
          etaDate: '2026-12-09',
          freightRate: 3650,
          priority: 'Express',
          status: 'In Transit',
          progressPct: 68,
          notes: 'High-value seal #SL-49102 verified at dock 14.'
        },
        {
          id: 'TRP-02',
          bookingRef: 'BK-2026-8846',
          customerId: 'PTY-302',
          customerName: 'NorthStar Cold Chain',
          routeId: 'RTE-02',
          origin: 'Atlanta, GA',
          destination: 'Miami, FL',
          vehicleId: 'VEH-102',
          vehicleUnit: 'TRK-102',
          driverId: 'DRV-202',
          driverName: 'Elena Rostova',
          cargoDescription: 'Temperature-Controlled Biologics (2°C - 4°C)',
          weightKg: 12400,
          distanceKm: 1068,
          pickupDate: '2026-12-08',
          etaDate: '2026-12-09',
          freightRate: 3250,
          priority: 'Priority',
          status: 'In Transit',
          progressPct: 54,
          notes: 'Continuous reefer telemetry active.'
        },
        {
          id: 'TRP-03',
          bookingRef: 'BK-2026-8847',
          customerId: 'PTY-308',
          customerName: 'BlueRidge Consumer Goods',
          routeId: 'RTE-03',
          origin: 'Newark, NJ',
          destination: 'Philadelphia, PA',
          vehicleId: 'VEH-106',
          vehicleUnit: 'TRK-106',
          driverId: 'DRV-206',
          driverName: 'Liam O’Connor',
          cargoDescription: 'E-Commerce Fulfillment Cartons',
          weightKg: 9800,
          distanceKm: 142,
          pickupDate: '2026-12-08',
          etaDate: '2026-12-08',
          freightRate: 840,
          priority: 'Standard',
          status: 'In Transit',
          progressPct: 82
        },
        {
          id: 'TRP-04',
          bookingRef: 'BK-2026-8848',
          customerId: 'PTY-303',
          customerName: 'Vanguard Industrial Steel',
          routeId: 'RTE-04',
          origin: 'Columbus, OH',
          destination: 'Chicago, IL',
          vehicleId: 'VEH-103',
          vehicleUnit: 'TRK-103',
          driverId: 'DRV-203',
          driverName: 'Devon Brooks',
          cargoDescription: 'Rolled Structural Steel Coils',
          weightKg: 19400,
          distanceKm: 572,
          pickupDate: '2026-12-09',
          etaDate: '2026-12-10',
          freightRate: 1620,
          priority: 'Standard',
          status: 'Assigned',
          progressPct: 25
        },
        {
          id: 'TRP-05',
          bookingRef: 'BK-2026-8849',
          customerId: 'PTY-304',
          customerName: 'Pacific Horizon Imports',
          routeId: 'RTE-06',
          origin: 'Los Angeles, CA',
          destination: 'Dallas, TX',
          cargoDescription: '40ft Containerized Apparel & Footwear',
          weightKg: 17500,
          distanceKm: 2310,
          pickupDate: '2026-12-10',
          etaDate: '2026-12-12',
          freightRate: 5100,
          priority: 'Express',
          status: 'Pending',
          progressPct: 10,
          notes: 'Awaiting tractor dispatch assignment.'
        },
        {
          id: 'TRP-06',
          bookingRef: 'BK-2026-8850',
          customerId: 'PTY-301',
          customerName: 'Apex Retail Supply Co.',
          routeId: 'RTE-05',
          origin: 'Chicago, IL',
          destination: 'Atlanta, GA',
          cargoDescription: 'Seasonal Home Goods & Appliances',
          weightKg: 15100,
          distanceKm: 1152,
          pickupDate: '2026-12-10',
          etaDate: '2026-12-11',
          freightRate: 2780,
          priority: 'Standard',
          status: 'Pending',
          progressPct: 10
        },
        {
          id: 'TRP-07',
          bookingRef: 'BK-2026-8841',
          customerId: 'PTY-302',
          customerName: 'NorthStar Cold Chain',
          routeId: 'RTE-01',
          origin: 'Chicago, IL',
          destination: 'Dallas, TX',
          vehicleId: 'VEH-102',
          vehicleUnit: 'TRK-102',
          driverId: 'DRV-202',
          driverName: 'Elena Rostova',
          cargoDescription: 'Medical Diagnostic Kits',
          weightKg: 11200,
          distanceKm: 1554,
          pickupDate: '2026-12-03',
          etaDate: '2026-12-05',
          freightRate: 3820,
          priority: 'Priority',
          status: 'Delivered',
          progressPct: 100
        },
        {
          id: 'TRP-08',
          bookingRef: 'BK-2026-8839',
          customerId: 'PTY-303',
          customerName: 'Vanguard Industrial Steel',
          routeId: 'RTE-04',
          origin: 'Columbus, OH',
          destination: 'Chicago, IL',
          vehicleId: 'VEH-101',
          vehicleUnit: 'TRK-101',
          driverId: 'DRV-201',
          driverName: 'Marcus Vance',
          cargoDescription: 'CNC Machined Assemblies',
          weightKg: 18200,
          distanceKm: 572,
          pickupDate: '2026-12-01',
          etaDate: '2026-12-02',
          freightRate: 1580,
          priority: 'Standard',
          status: 'Delivered',
          progressPct: 100
        },
        {
          id: 'TRP-09',
          bookingRef: 'BK-2026-8836',
          customerId: 'PTY-301',
          customerName: 'Apex Retail Supply Co.',
          routeId: 'RTE-05',
          origin: 'Chicago, IL',
          destination: 'Atlanta, GA',
          vehicleId: 'VEH-105',
          vehicleUnit: 'BOX-205',
          driverId: 'DRV-205',
          driverName: 'Hannah Kim',
          cargoDescription: 'Store Fixture Display Kits',
          weightKg: 7600,
          distanceKm: 1152,
          pickupDate: '2026-11-28',
          etaDate: '2026-11-30',
          freightRate: 2650,
          priority: 'Standard',
          status: 'Delivered',
          progressPct: 100
        },
        {
          id: 'TRP-10',
          bookingRef: 'BK-2026-8832',
          customerId: 'PTY-304',
          customerName: 'Pacific Horizon Imports',
          routeId: 'RTE-03',
          origin: 'Newark, NJ',
          destination: 'Philadelphia, PA',
          vehicleId: 'VEH-106',
          vehicleUnit: 'TRK-106',
          driverId: 'DRV-206',
          driverName: 'Liam O’Connor',
          cargoDescription: 'Port Drayage Batch #991',
          weightKg: 14100,
          distanceKm: 142,
          pickupDate: '2026-11-25',
          etaDate: '2026-11-25',
          freightRate: 820,
          priority: 'Standard',
          status: 'Delivered',
          progressPct: 100
        }
      ],
      fuelLogs: [
        {
          id: 'FUL-01',
          date: '2026-12-08',
          vehicleId: 'VEH-101',
          vehicleUnit: 'TRK-101',
          driverId: 'DRV-201',
          driverName: 'Marcus Vance',
          station: 'Pilot Travel Center #412 - Tulsa, OK',
          liters: 410,
          pricePerLiter: 1.04,
          totalCost: 426.4,
          odometerKm: 112180,
          fuelCardLast4: '4821'
        },
        {
          id: 'FUL-02',
          date: '2026-12-08',
          vehicleId: 'VEH-102',
          vehicleUnit: 'TRK-102',
          driverId: 'DRV-202',
          driverName: 'Elena Rostova',
          station: 'Pilot Petro #118 - Orlando, FL',
          liters: 365,
          pricePerLiter: 1.06,
          totalCost: 386.9,
          odometerKm: 147920,
          fuelCardLast4: '9914'
        },
        {
          id: 'FUL-03',
          date: '2026-12-06',
          vehicleId: 'VEH-103',
          vehicleUnit: 'TRK-103',
          driverId: 'DRV-203',
          driverName: 'Devon Brooks',
          station: 'Love’s Fuel Stop #205 - Indianapolis, IN',
          liters: 320,
          pricePerLiter: 1.01,
          totalCost: 323.2,
          odometerKm: 86110,
          fuelCardLast4: '3307'
        },
        {
          id: 'FUL-04',
          date: '2026-12-04',
          vehicleId: 'VEH-105',
          vehicleUnit: 'BOX-205',
          driverId: 'DRV-205',
          driverName: 'Hannah Kim',
          station: 'Pilot Petro #092 - Atlanta, GA',
          liters: 185,
          pricePerLiter: 0.99,
          totalCost: 183.15,
          odometerKm: 54010,
          fuelCardLast4: '7103'
        },
        {
          id: 'FUL-05',
          date: '2026-12-02',
          vehicleId: 'VEH-101',
          vehicleUnit: 'TRK-101',
          driverId: 'DRV-201',
          driverName: 'Marcus Vance',
          station: 'TA Petro #044 - Joliet, IL',
          liters: 390,
          pricePerLiter: 1.03,
          totalCost: 401.7,
          odometerKm: 110620,
          fuelCardLast4: '4821'
        },
        {
          id: 'FUL-06',
          date: '2026-11-29',
          vehicleId: 'VEH-107',
          vehicleUnit: 'VAN-307',
          driverId: 'DRV-207',
          driverName: 'Tariq Al-Mansoor',
          station: 'Chevron Commercial #881 - Carson, CA',
          liters: 92,
          pricePerLiter: 1.24,
          totalCost: 114.08,
          odometerKm: 71740,
          fuelCardLast4: '5519'
        }
      ],
      maintenanceRecords: [
        {
          id: 'MNT-01',
          workOrderNo: 'WO-2026-310',
          vehicleId: 'VEH-104',
          vehicleUnit: 'TRK-104',
          vendorId: 'PTY-305',
          vendorName: 'Midwest Fleet Works',
          type: 'Preventive',
          description: '200k km PM-B service, DPF filter cleaning & air brake slack inspection',
          scheduledDate: '2026-12-08',
          odometerKm: 204110,
          estimatedCost: 1850,
          status: 'In Progress'
        },
        {
          id: 'MNT-02',
          workOrderNo: 'WO-2026-311',
          vehicleId: 'VEH-108',
          vehicleUnit: 'TRK-108',
          vendorId: 'PTY-307',
          vendorName: 'Atlas Tire & Alignment',
          type: 'Corrective',
          description: 'Rear drive axle differential seal replacement & alignment',
          scheduledDate: '2026-12-10',
          odometerKm: 268400,
          estimatedCost: 2420,
          status: 'Scheduled'
        },
        {
          id: 'MNT-03',
          workOrderNo: 'WO-2026-312',
          vehicleId: 'VEH-105',
          vehicleUnit: 'BOX-205',
          vendorId: 'PTY-305',
          vendorName: 'Midwest Fleet Works',
          type: 'Inspection',
          description: 'Annual DOT safety inspection & liftgate hydraulic check',
          scheduledDate: '2026-12-14',
          odometerKm: 54200,
          estimatedCost: 480,
          status: 'Scheduled'
        },
        {
          id: 'MNT-04',
          workOrderNo: 'WO-2026-304',
          vehicleId: 'VEH-102',
          vehicleUnit: 'TRK-102',
          vendorId: 'PTY-307',
          vendorName: 'Atlas Tire & Alignment',
          type: 'Tire Service',
          description: 'Steer axle tire pair replacement (Michelin XZA3+)',
          scheduledDate: '2026-12-01',
          odometerKm: 146800,
          estimatedCost: 1340,
          status: 'Completed'
        },
        {
          id: 'MNT-05',
          workOrderNo: 'WO-2026-298',
          vehicleId: 'VEH-101',
          vehicleUnit: 'TRK-101',
          vendorId: 'PTY-305',
          vendorName: 'Midwest Fleet Works',
          type: 'Preventive',
          description: 'Synthetic oil change, fuel water separator & coolant flush',
          scheduledDate: '2026-11-24',
          odometerKm: 109900,
          estimatedCost: 760,
          status: 'Completed'
        }
      ],
      ledgerEntries: [
        {
          id: 'LDG-01',
          reference: 'INC-2026-901',
          date: '2026-12-07',
          type: 'Income',
          category: 'Freight Billing',
          partyName: 'NorthStar Cold Chain',
          tripRef: 'BK-2026-8841',
          description: 'Settlement for INV-2026-0101 (Medical Diagnostic Kits)',
          amount: 4144.7,
          paymentMethod: 'ACH Transfer',
          status: 'Cleared'
        },
        {
          id: 'LDG-02',
          reference: 'INC-2026-902',
          date: '2026-12-05',
          type: 'Income',
          category: 'Freight Billing',
          partyName: 'Vanguard Industrial Steel',
          tripRef: 'BK-2026-8839',
          description: 'Payment for Columbus → Chicago steel haul',
          amount: 3420,
          paymentMethod: 'Wire',
          status: 'Cleared'
        },
        {
          id: 'LDG-03',
          reference: 'INC-2026-903',
          date: '2026-12-03',
          type: 'Income',
          category: 'Contract Retainer',
          partyName: 'Apex Retail Supply Co.',
          description: 'Monthly dedicated corridor retainer fee',
          amount: 12500,
          paymentMethod: 'ACH Transfer',
          status: 'Cleared'
        },
        {
          id: 'LDG-04',
          reference: 'INC-2026-904',
          date: '2026-11-29',
          type: 'Income',
          category: 'Freight Billing',
          partyName: 'Pacific Horizon Imports',
          tripRef: 'BK-2026-8832',
          description: 'Port drayage settlement batch #991',
          amount: 2890,
          paymentMethod: 'ACH Transfer',
          status: 'Cleared'
        },
        {
          id: 'LDG-05',
          reference: 'EXP-2026-401',
          date: '2026-12-08',
          type: 'Expense',
          category: 'Fuel',
          partyName: 'Pilot Petro Network',
          description: 'Fleet fuel batch billing (TRK-101 & TRK-102)',
          amount: 813.3,
          paymentMethod: 'Fuel Card',
          status: 'Cleared'
        },
        {
          id: 'LDG-06',
          reference: 'EXP-2026-402',
          date: '2026-12-06',
          type: 'Expense',
          category: 'Driver Payroll',
          partyName: 'Fleet Driver Payroll Cycle',
          description: 'Bi-weekly driver mileage & safety bonus payout',
          amount: 8420,
          paymentMethod: 'ACH Transfer',
          status: 'Cleared'
        },
        {
          id: 'LDG-07',
          reference: 'EXP-2026-403',
          date: '2026-12-04',
          type: 'Expense',
          category: 'Maintenance',
          partyName: 'Atlas Tire & Alignment',
          description: 'Steer axle tire replacement (TRK-102)',
          amount: 1340,
          paymentMethod: 'Corporate Card',
          status: 'Cleared'
        },
        {
          id: 'LDG-08',
          reference: 'EXP-2026-404',
          date: '2026-12-02',
          type: 'Expense',
          category: 'Insurance',
          partyName: 'Commercial Cargo Assurance',
          description: 'Monthly fleet liability & cargo umbrella policy',
          amount: 2650,
          paymentMethod: 'ACH Transfer',
          status: 'Cleared'
        },
        {
          id: 'LDG-09',
          reference: 'EXP-2026-405',
          date: '2026-12-01',
          type: 'Expense',
          category: 'Tolls & Permits',
          partyName: 'E-ZPass / PrePass Fleet',
          description: 'Automated interstate toll & weigh station pass',
          amount: 540,
          paymentMethod: 'Corporate Card',
          status: 'Cleared'
        }
      ],
      invoices: [
        {
          id: 'INV-01',
          invoiceNumber: 'INV-2026-0101',
          customerId: 'PTY-302',
          customerName: 'NorthStar Cold Chain',
          tripRef: 'BK-2026-8841',
          issueDate: '2026-12-05',
          dueDate: '2026-12-20',
          lineItems: [
            { description: 'Reefer Linehaul: Chicago, IL → Dallas, TX', quantity: 1, unitPrice: 3600 },
            { description: 'Continuous Cold Telemetry Surcharge', quantity: 1, unitPrice: 220 }
          ],
          taxRatePct: 8.5,
          subtotal: 3820,
          taxAmount: 324.7,
          totalAmount: 4144.7,
          paidAmount: 4144.7,
          status: 'Paid',
          notes: 'Settled via ACH transfer.'
        },
        {
          id: 'INV-02',
          invoiceNumber: 'INV-2026-0102',
          customerId: 'PTY-301',
          customerName: 'Apex Retail Supply Co.',
          tripRef: 'BK-2026-8836',
          issueDate: '2026-11-18',
          dueDate: '2026-12-02',
          lineItems: [
            { description: 'Dedicated Box Freight: Chicago → Atlanta', quantity: 1, unitPrice: 4150 },
            { description: 'Liftgate & Dock Detention (2 hrs)', quantity: 2, unitPrice: 145 }
          ],
          taxRatePct: 8.5,
          subtotal: 4440,
          taxAmount: 377.4,
          totalAmount: 4817.4,
          paidAmount: 0,
          status: 'Overdue',
          notes: 'Reminder sent to AP team on Dec 4.'
        },
        {
          id: 'INV-03',
          invoiceNumber: 'INV-2026-0103',
          customerId: 'PTY-303',
          customerName: 'Vanguard Industrial Steel',
          tripRef: 'BK-2026-8839',
          issueDate: '2026-12-02',
          dueDate: '2027-01-16',
          lineItems: [
            { description: 'Heavy Linehaul: Columbus, OH → Chicago, IL', quantity: 1, unitPrice: 6800 },
            { description: 'Flatbed Tarping & Chain Securement', quantity: 1, unitPrice: 350 }
          ],
          taxRatePct: 8.5,
          subtotal: 7150,
          taxAmount: 607.75,
          totalAmount: 7757.75,
          paidAmount: 3420,
          status: 'Partial',
          notes: 'First installment cleared; remaining balance on Net 45.'
        },
        {
          id: 'INV-04',
          invoiceNumber: 'INV-2026-0104',
          customerId: 'PTY-301',
          customerName: 'Apex Retail Supply Co.',
          tripRef: 'BK-2026-8845',
          issueDate: '2026-12-07',
          dueDate: '2027-01-06',
          lineItems: [
            { description: 'Express Linehaul: Chicago, IL → Dallas, TX', quantity: 1, unitPrice: 3650 },
            { description: 'Fuel Surcharge Index (6%)', quantity: 1, unitPrice: 219 }
          ],
          taxRatePct: 8.5,
          subtotal: 3869,
          taxAmount: 328.87,
          totalAmount: 4197.87,
          paidAmount: 0,
          status: 'Sent'
        },
        {
          id: 'INV-05',
          invoiceNumber: 'INV-2026-0105',
          customerId: 'PTY-304',
          customerName: 'Pacific Horizon Imports',
          tripRef: 'BK-2026-8832',
          issueDate: '2026-12-08',
          dueDate: '2027-01-07',
          lineItems: [
            { description: 'EV Port Drayage: Newark → Philadelphia', quantity: 3, unitPrice: 820 }
          ],
          taxRatePct: 8.5,
          subtotal: 2460,
          taxAmount: 209.1,
          totalAmount: 2669.1,
          paidAmount: 0,
          status: 'Draft',
          notes: 'Pending POD attachment verification.'
        }
      ]
    };
  }
}
