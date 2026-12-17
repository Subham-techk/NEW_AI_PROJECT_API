import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormArray, FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Invoice, InvoiceStatus, LedgerEntry } from '../../core/models/tms.models';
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
  selector: 'app-invoices',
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
  templateUrl: './invoices.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class InvoicesComponent {
  protected readonly store = inject(TmsStoreService);
  private readonly fb = inject(FormBuilder);
  private readonly toast = inject(ToastService);

  protected readonly statusFilter = signal<'All' | InvoiceStatus>('All');
  protected readonly searchTerm = signal<string>('');
  protected readonly drawerOpen = signal<boolean>(false);
  protected readonly editingId = signal<string | null>(null);
  protected readonly previewInvoice = signal<Invoice | null>(null);
  protected readonly paymentTarget = signal<Invoice | null>(null);
  protected readonly deleteTarget = signal<Invoice | null>(null);

  protected readonly invoiceStatusOptions: SelectOption[] = [
    { value: 'Draft', label: 'Draft' },
    { value: 'Sent', label: 'Sent' },
    { value: 'Partial', label: 'Partial' },
    { value: 'Paid', label: 'Paid' },
    { value: 'Overdue', label: 'Overdue' }
  ];

  protected readonly paymentMethodOptions: SelectOption[] = [
    { value: 'ACH Transfer', label: 'ACH Transfer' },
    { value: 'Wire', label: 'Wire' },
    { value: 'Corporate Card', label: 'Corporate Card' },
    { value: 'Check', label: 'Check' }
  ];

  protected readonly customerOptions = computed<SelectOption[]>(() =>
    this.store.customers().map((c) => ({
      value: c.id,
      label: c.companyName,
      sublabel: `${c.city} · ${c.paymentTerms}`
    }))
  );

  protected readonly tripOptions = computed<SelectOption[]>(() => [
    { value: '', label: '-- Consolidated / None --' },
    ...this.store.trips().map((t) => ({
      value: t.bookingRef,
      label: t.bookingRef,
      sublabel: `${t.origin} → ${t.destination}`
    }))
  ]);

  protected readonly columns: TableColumn<Invoice>[] = [
    { key: 'invoiceNumber', label: 'Invoice #', sortable: true },
    { key: 'customerName', label: 'Customer & Trip', sortable: true },
    { key: 'dates', label: 'Issued / Due', sortable: true, valueFn: (i) => i.dueDate },
    { key: 'totalAmount', label: 'Total', sortable: true, align: 'right' },
    { key: 'balance', label: 'Balance Due', align: 'right' },
    { key: 'status', label: 'Status', sortable: true },
    { key: 'actions', label: 'Actions', align: 'right' }
  ];

  protected readonly invoiceForm = this.fb.nonNullable.group({
    invoiceNumber: ['', Validators.required],
    customerId: ['', Validators.required],
    tripRef: [''],
    issueDate: ['2026-12-08', Validators.required],
    dueDate: ['2027-01-07', Validators.required],
    taxRatePct: [8.5, [Validators.required, Validators.min(0), Validators.max(30)]],
    status: ['Sent' as InvoiceStatus, Validators.required],
    notes: [''],
    lineItems: this.fb.array([])
  });

  protected readonly paymentForm = this.fb.nonNullable.group({
    amount: [0, [Validators.required, Validators.min(1)]],
    method: ['ACH Transfer' as LedgerEntry['paymentMethod'], Validators.required],
    date: ['2026-12-08', Validators.required]
  });

  get lineItemsArray(): FormArray {
    return this.invoiceForm.controls.lineItems;
  }

  protected readonly filteredInvoices = computed(() => {
    const status = this.statusFilter();
    const q = this.searchTerm().trim().toLowerCase();
    return this.store.invoices().filter((inv) => {
      if (status !== 'All' && inv.status !== status) return false;
      if (!q) return true;
      return (
        inv.invoiceNumber.toLowerCase().includes(q) ||
        inv.customerName.toLowerCase().includes(q) ||
        (inv.tripRef ?? '').toLowerCase().includes(q)
      );
    });
  });

  protected readonly totalBilled = computed(() =>
    this.store.invoices().reduce((s, i) => s + i.totalAmount, 0)
  );

  protected readonly totalCollected = computed(() =>
    this.store.invoices().reduce((s, i) => s + i.paidAmount, 0)
  );

  protected money(val: number): string {
    return formatCurrency(val, this.store.settings().currency);
  }

  protected balanceOf(inv: Invoice): number {
    return Math.max(0, Number((inv.totalAmount - inv.paidAmount).toFixed(2)));
  }

  protected formSubtotal(): number {
    return this.lineItemsArray.controls.reduce((sum, ctrl) => {
      const qty = Number(ctrl.get('quantity')?.value ?? 0);
      const price = Number(ctrl.get('unitPrice')?.value ?? 0);
      return sum + qty * price;
    }, 0);
  }

  protected formTotal(): number {
    const sub = this.formSubtotal();
    const tax = Number(this.invoiceForm.controls.taxRatePct.value ?? 0);
    return Number((sub * (1 + tax / 100)).toFixed(2));
  }

  protected addLineItem(description = '', quantity = 1, unitPrice = 500): void {
    this.lineItemsArray.push(
      this.fb.nonNullable.group({
        description: [description, Validators.required],
        quantity: [quantity, [Validators.required, Validators.min(1)]],
        unitPrice: [unitPrice, [Validators.required, Validators.min(0)]]
      })
    );
  }

  protected removeLineItem(index: number): void {
    if (this.lineItemsArray.length > 1) {
      this.lineItemsArray.removeAt(index);
    }
  }

  protected openCreate(): void {
    this.editingId.set(null);
    this.lineItemsArray.clear();
    this.addLineItem('Linehaul Freight Service', 1, 2400);
    const firstCustomer = this.store.customers()[0];
    const seq = Math.floor(106 + Math.random() * 80);
    this.invoiceForm.reset({
      invoiceNumber: `${this.store.settings().invoicePrefix}-0${seq}`,
      customerId: firstCustomer?.id ?? '',
      tripRef: '',
      issueDate: '2026-12-08',
      dueDate: '2027-01-07',
      taxRatePct: this.store.settings().defaultTaxPct,
      status: 'Sent',
      notes: ''
    });
    this.drawerOpen.set(true);
  }

  protected openEdit(inv: Invoice): void {
    this.editingId.set(inv.id);
    this.lineItemsArray.clear();
    for (const item of inv.lineItems) {
      this.addLineItem(item.description, item.quantity, item.unitPrice);
    }
    this.invoiceForm.patchValue({
      invoiceNumber: inv.invoiceNumber,
      customerId: inv.customerId,
      tripRef: inv.tripRef ?? '',
      issueDate: inv.issueDate,
      dueDate: inv.dueDate,
      taxRatePct: inv.taxRatePct,
      status: inv.status,
      notes: inv.notes ?? ''
    });
    this.drawerOpen.set(true);
  }

  protected submitInvoice(): void {
    if (this.invoiceForm.invalid) {
      this.invoiceForm.markAllAsTouched();
      return;
    }
    const raw = this.invoiceForm.getRawValue();
    const customer = this.store.customers().find((c) => c.id === raw.customerId);
    const items = (raw.lineItems as { description: string; quantity: number; unitPrice: number }[]).map((li) => ({
      description: li.description,
      quantity: Number(li.quantity),
      unitPrice: Number(li.unitPrice)
    }));
    const subtotal = Number(items.reduce((s, i) => s + i.quantity * i.unitPrice, 0).toFixed(2));
    const taxAmount = Number(((subtotal * Number(raw.taxRatePct)) / 100).toFixed(2));
    const totalAmount = Number((subtotal + taxAmount).toFixed(2));
    const existing = this.editingId()
      ? this.store.invoices().find((i) => i.id === this.editingId())
      : undefined;

    this.store.saveInvoice(
      {
        invoiceNumber: raw.invoiceNumber,
        customerId: raw.customerId,
        customerName: customer?.companyName ?? 'Customer',
        tripRef: raw.tripRef || undefined,
        issueDate: raw.issueDate,
        dueDate: raw.dueDate,
        lineItems: items,
        taxRatePct: Number(raw.taxRatePct),
        subtotal,
        taxAmount,
        totalAmount,
        paidAmount: existing?.paidAmount ?? (raw.status === 'Paid' ? totalAmount : 0),
        status: raw.status,
        notes: raw.notes || undefined
      },
      this.editingId() ?? undefined
    );
    this.drawerOpen.set(false);
    this.toast.success(
      this.editingId() ? 'Invoice updated' : 'Invoice created',
      `${raw.invoiceNumber} (${this.money(totalAmount)}) saved.`
    );
  }

  protected openPaymentModal(inv: Invoice): void {
    this.paymentTarget.set(inv);
    this.paymentForm.reset({
      amount: this.balanceOf(inv),
      method: 'ACH Transfer',
      date: '2026-12-08'
    });
  }

  protected submitPayment(): void {
    const target = this.paymentTarget();
    if (!target || this.paymentForm.invalid) {
      this.paymentForm.markAllAsTouched();
      return;
    }
    const raw = this.paymentForm.getRawValue();
    this.store.recordInvoicePayment(target.id, Number(raw.amount), raw.method, raw.date);
    this.paymentTarget.set(null);
    this.toast.success(
      'Payment recorded',
      `${this.money(Number(raw.amount))} applied to ${target.invoiceNumber} and posted to ledger.`
    );
  }

  protected printInvoice(): void {
    window.print();
  }

  protected confirmDelete(): void {
    const target = this.deleteTarget();
    if (!target) return;
    this.store.deleteInvoice(target.id);
    this.deleteTarget.set(null);
    this.toast.info('Invoice deleted', `${target.invoiceNumber} removed.`);
  }
}
