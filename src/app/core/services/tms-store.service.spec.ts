import { TestBed } from '@angular/core/testing';
import { TmsStoreService } from './tms-store.service';

describe('TmsStoreService', () => {
  let store: TmsStoreService;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({});
    store = TestBed.inject(TmsStoreService);
    store.resetDemoData();
  });

  it('should initialize seeded fleet, trip, and finance datasets', () => {
    expect(store.vehicles().length).toBeGreaterThanOrEqual(8);
    expect(store.drivers().length).toBeGreaterThanOrEqual(8);
    expect(store.trips().length).toBeGreaterThanOrEqual(10);
    expect(store.invoices().length).toBeGreaterThanOrEqual(5);
  });

  it('should record an invoice payment and append a cleared income entry', () => {
    const target = store.invoices().find((i) => i.status === 'Overdue')!;
    const initialIncomeCount = store.ledgerEntries().filter((e) => e.type === 'Income').length;
    const balance = Number((target.totalAmount - target.paidAmount).toFixed(2));

    store.recordInvoicePayment(target.id, balance, 'ACH Transfer', '2026-12-08');

    const updated = store.invoices().find((i) => i.id === target.id)!;
    expect(updated.status).toBe('Paid');
    expect(store.ledgerEntries().filter((e) => e.type === 'Income').length).toBe(initialIncomeCount + 1);
  });

  it('should sync vehicle and driver pairing cleanly', () => {
    const v = store.vehicles()[0];
    const d = store.drivers()[2];
    store.assignDriverToVehicle(v.id, d.id);

    const updatedVehicle = store.vehicles().find((item) => item.id === v.id)!;
    const updatedDriver = store.drivers().find((item) => item.id === d.id)!;
    expect(updatedVehicle.assignedDriverId).toBe(d.id);
    expect(updatedDriver.assignedVehicleId).toBe(v.id);
  });
});
