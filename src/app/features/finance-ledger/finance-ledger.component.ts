import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { LedgerEntry, LedgerEntryType } from '../../core/models/tms.models';
import { TmsStoreService } from '../../core/services/tms-store.service';
import { ToastService } from '../../core/services/toast.service';
import { exportToCsv, formatCurrency } from '../../core/utils/formatters';
import { AppIconComponent } from '../../shared/components/app-icon/app-icon.component';
import { DonutChartComponent, DonutSlice } from '../../shared/components/charts/donut-chart.component';
import { ConfirmDialogComponent } from '../../shared/components/confirm-dialog/confirm-dialog.component';
import { AppCellDirective, DataTableComponent, TableColumn } from '../../shared/components/data-table/data-table.component';
import { ModalDrawerComponent } from '../../shared/components/modal-drawer/modal-drawer.component';
import { PageHeaderComponent } from '../../shared/components/page-header/page-header.component';
import { SearchableSelectComponent, SelectOption } from '../../shared/components/searchable-select/searchable-select.component';
import { StatCardComponent } from '../../shared/components/stat-card/stat-card.component';
import { StatusBadgeComponent } from '../../shared/components/status-badge/status-badge.component';

@Component({
  selector: 'app-finance-ledger',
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
    DonutChartComponent,
    SearchableSelectComponent
  ],
  templateUrl: './finance-ledger.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class FinanceLedgerComponent {
  protected readonly store = inject(TmsStoreService);
  private readonly fb = inject(FormBuilder);
  private readonly toast = inject(ToastService);

  protected readonly typeFilter = signal<'All' | LedgerEntryType>('All');
  protected readonly searchTerm = signal<string>('');
  protected readonly drawerOpen = signal<boolean>(false);
  protected readonly editingId = signal<string | null>(null);
  protected readonly deleteTarget = signal<LedgerEntry | null>(null);

  protected readonly typeOptions: SelectOption[] = [
    { value: 'Income', label: 'Income' },
    { value: 'Expense', label: 'Expense' }
  ];

  protected readonly categoryOptions: SelectOption[] = [
    { value: 'Freight Billing', label: 'Freight Billing', sublabel: 'Income' },
    { value: 'Contract Retainer', label: 'Contract Retainer', sublabel: 'Income' },
    { value: 'Fuel', label: 'Fuel', sublabel: 'Expense' },
    { value: 'Maintenance', label: 'Maintenance', sublabel: 'Expense' },
    { value: 'Driver Payroll', label: 'Driver Payroll', sublabel: 'Expense' },
    { value: 'Insurance', label: 'Insurance', sublabel: 'Expense' },
    { value: 'Tolls & Permits', label: 'Tolls & Permits', sublabel: 'Expense' }
  ];

  protected readonly paymentMethodOptions: SelectOption[] = [
    { value: 'ACH Transfer', label: 'ACH Transfer' },
    { value: 'Wire', label: 'Wire' },
    { value: 'Corporate Card', label: 'Corporate Card' },
    { value: 'Fuel Card', label: 'Fuel Card' },
    { value: 'Check', label: 'Check' }
  ];

  protected readonly settlementStatusOptions: SelectOption[] = [
    { value: 'Cleared', label: 'Cleared' },
    { value: 'Pending', label: 'Pending' }
  ];

  protected readonly columns: TableColumn<LedgerEntry>[] = [
    { key: 'reference', label: 'Reference & Date', sortable: true },
    { key: 'type', label: 'Type', sortable: true },
    { key: 'category', label: 'Category & Party', sortable: true },
    { key: 'paymentMethod', label: 'Method' },
    { key: 'amount', label: 'Amount', sortable: true, align: 'right' },
    { key: 'status', label: 'Status', sortable: true },
    { key: 'actions', label: 'Actions', align: 'right' }
  ];

  protected readonly form = this.fb.nonNullable.group({
    reference: ['', Validators.required],
    date: ['2026-12-08', Validators.required],
    type: ['Expense' as LedgerEntryType, Validators.required],
    category: ['Fuel', Validators.required],
    partyName: ['', Validators.required],
    tripRef: [''],
    description: ['', [Validators.required, Validators.minLength(4)]],
    amount: [250, [Validators.required, Validators.min(1)]],
    paymentMethod: ['ACH Transfer' as LedgerEntry['paymentMethod'], Validators.required],
    status: ['Cleared' as LedgerEntry['status'], Validators.required]
  });

  protected readonly filteredEntries = computed(() => {
    const kind = this.typeFilter();
    const q = this.searchTerm().trim().toLowerCase();
    return this.store.ledgerEntries().filter((e) => {
      if (kind !== 'All' && e.type !== kind) return false;
      if (!q) return true;
      return (
        e.reference.toLowerCase().includes(q) ||
        e.partyName.toLowerCase().includes(q) ||
        e.category.toLowerCase().includes(q) ||
        e.description.toLowerCase().includes(q)
      );
    });
  });

  protected readonly operatingMarginPct = computed(() => {
    const inc = this.store.totalIncome();
    if (!inc) return 0;
    return Math.round((this.store.netOperatingProfit() / inc) * 100);
  });

  protected readonly expenseBreakdownSlices = computed<DonutSlice[]>(() => {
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

  protected readonly incomeBreakdownSlices = computed<DonutSlice[]>(() => {
    const palette = ['#10b981', '#e0bb62', '#e79a7b'];
    const totals = new Map<string, number>();
    for (const e of this.store.ledgerEntries()) {
      if (e.type === 'Income') {
        totals.set(e.category, (totals.get(e.category) ?? 0) + e.amount);
      }
    }
    return Array.from(totals.entries()).map(([label, value], idx) => ({
      label,
      value: Math.round(value),
      color: palette[idx % palette.length]
    }));
  });

  protected money(val: number): string {
    return formatCurrency(val, this.store.settings().currency);
  }

  protected openCreate(defaultType: LedgerEntryType = 'Expense'): void {
    this.editingId.set(null);
    this.form.reset({
      reference: `${defaultType === 'Income' ? 'INC' : 'EXP'}-2026-${Math.floor(410 + Math.random() * 500)}`,
      date: '2026-12-08',
      type: defaultType,
      category: defaultType === 'Income' ? 'Freight Billing' : 'Fuel',
      partyName: '',
      tripRef: '',
      description: '',
      amount: 450,
      paymentMethod: 'ACH Transfer',
      status: 'Cleared'
    });
    this.drawerOpen.set(true);
  }

  protected openEdit(entry: LedgerEntry): void {
    this.editingId.set(entry.id);
    this.form.reset({
      reference: entry.reference,
      date: entry.date,
      type: entry.type,
      category: entry.category,
      partyName: entry.partyName,
      tripRef: entry.tripRef ?? '',
      description: entry.description,
      amount: entry.amount,
      paymentMethod: entry.paymentMethod,
      status: entry.status
    });
    this.drawerOpen.set(true);
  }

  protected submitForm(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const raw = this.form.getRawValue();
    this.store.saveLedgerEntry(
      {
        ...raw,
        amount: Number(raw.amount),
        tripRef: raw.tripRef || undefined
      },
      this.editingId() ?? undefined
    );
    this.drawerOpen.set(false);
    this.toast.success(
      this.editingId() ? 'Ledger entry updated' : 'Transaction recorded',
      `${raw.reference} (${this.money(Number(raw.amount))}) posted.`
    );
  }

  protected confirmDelete(): void {
    const target = this.deleteTarget();
    if (!target) return;
    this.store.deleteLedgerEntry(target.id);
    this.deleteTarget.set(null);
    this.toast.info('Transaction deleted', `${target.reference} removed.`);
  }

  protected exportCsv(): void {
    exportToCsv(
      'meridian-tms-ledger.csv',
      ['Reference', 'Date', 'Type', 'Category', 'Party', 'Method', 'Amount', 'Status'],
      this.filteredEntries().map((e) => [
        e.reference,
        e.date,
        e.type,
        e.category,
        e.partyName,
        e.paymentMethod,
        e.amount,
        e.status
      ])
    );
    this.toast.success('Ledger exported', 'CSV downloaded.');
  }
}
