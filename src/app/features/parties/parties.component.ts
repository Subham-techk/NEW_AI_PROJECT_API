import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { Party, PartyKind, PartyStatus } from '../../core/models/tms.models';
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
  selector: 'app-parties',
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
  templateUrl: './parties.component.html',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class PartiesComponent {
  protected readonly store = inject(TmsStoreService);
  private readonly fb = inject(FormBuilder);
  private readonly toast = inject(ToastService);
  private readonly route = inject(ActivatedRoute);

  protected readonly kindFilter = signal<'All' | PartyKind>('All');
  protected readonly searchTerm = signal<string>('');
  protected readonly drawerOpen = signal<boolean>(false);
  protected readonly editingId = signal<string | null>(null);
  protected readonly deleteTarget = signal<Party | null>(null);

  protected readonly kindOptions: SelectOption[] = [
    { value: 'Customer', label: 'Customer (Shipper)' },
    { value: 'Vendor', label: 'Vendor (Supplier / Workshop)' }
  ];

  protected readonly statusOptions: SelectOption[] = [
    { value: 'Active', label: 'Active' },
    { value: 'On Hold', label: 'On Hold' },
    { value: 'Inactive', label: 'Inactive' }
  ];

  protected readonly paymentTermsOptions: SelectOption[] = [
    { value: 'Net 15', label: 'Net 15' },
    { value: 'Net 30', label: 'Net 30' },
    { value: 'Net 45', label: 'Net 45' },
    { value: 'Due on Receipt', label: 'Due on Receipt' }
  ];

  protected readonly columns: TableColumn<Party>[] = [
    { key: 'code', label: 'Partner', sortable: true },
    { key: 'kind', label: 'Role & Category', sortable: true },
    { key: 'contactName', label: 'Primary Contact', sortable: true },
    { key: 'paymentTerms', label: 'Terms & Limit' },
    { key: 'balanceAmount', label: 'Open Balance', sortable: true, align: 'right' },
    { key: 'status', label: 'Status', sortable: true },
    { key: 'actions', label: 'Actions', align: 'right' }
  ];

  protected readonly form = this.fb.nonNullable.group({
    code: ['', Validators.required],
    kind: ['Customer' as PartyKind, Validators.required],
    companyName: ['', [Validators.required, Validators.minLength(2)]],
    category: ['', Validators.required],
    contactName: ['', Validators.required],
    email: ['', [Validators.required, Validators.email]],
    phone: ['', Validators.required],
    city: ['', Validators.required],
    country: ['USA', Validators.required],
    taxId: ['', Validators.required],
    paymentTerms: ['Net 30' as Party['paymentTerms'], Validators.required],
    creditLimit: [100000, [Validators.required, Validators.min(0)]],
    balanceAmount: [0, [Validators.required, Validators.min(0)]],
    totalOrders: [0, [Validators.required, Validators.min(0)]],
    status: ['Active' as PartyStatus, Validators.required]
  });

  constructor() {
    this.route.data.subscribe((data) => {
      if (data['initialKind']) {
        this.kindFilter.set(data['initialKind']);
      }
    });
  }

  protected readonly filteredParties = computed(() => {
    const kind = this.kindFilter();
    const q = this.searchTerm().trim().toLowerCase();
    return this.store.parties().filter((p) => {
      if (kind !== 'All' && p.kind !== kind) return false;
      if (!q) return true;
      return (
        p.companyName.toLowerCase().includes(q) ||
        p.code.toLowerCase().includes(q) ||
        p.contactName.toLowerCase().includes(q) ||
        p.city.toLowerCase().includes(q)
      );
    });
  });

  protected readonly customerBalance = computed(() =>
    this.store.customers().reduce((s, c) => s + c.balanceAmount, 0)
  );

  protected readonly vendorBalance = computed(() =>
    this.store.vendors().reduce((s, v) => s + v.balanceAmount, 0)
  );

  protected money(val: number): string {
    return formatCurrency(val, this.store.settings().currency);
  }

  protected openCreate(): void {
    this.editingId.set(null);
    const defaultKind: PartyKind = this.kindFilter() === 'Vendor' ? 'Vendor' : 'Customer';
    this.form.reset({
      code: `${defaultKind === 'Customer' ? 'CUST' : 'VEND'}-${Math.floor(1010 + Math.random() * 880)}`,
      kind: defaultKind,
      companyName: '',
      category: defaultKind === 'Customer' ? 'Retail Distribution' : 'Maintenance & Repair',
      contactName: '',
      email: '',
      phone: '',
      city: '',
      country: 'USA',
      taxId: '',
      paymentTerms: 'Net 30',
      creditLimit: 100000,
      balanceAmount: 0,
      totalOrders: 0,
      status: 'Active'
    });
    this.drawerOpen.set(true);
  }

  protected openEdit(party: Party): void {
    this.editingId.set(party.id);
    this.form.reset({ ...party });
    this.drawerOpen.set(true);
  }

  protected submitForm(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const raw = this.form.getRawValue();
    this.store.saveParty(
      {
        ...raw,
        creditLimit: Number(raw.creditLimit),
        balanceAmount: Number(raw.balanceAmount),
        totalOrders: Number(raw.totalOrders)
      },
      this.editingId() ?? undefined
    );
    this.drawerOpen.set(false);
    this.toast.success(
      this.editingId() ? 'Partner updated' : 'Partner added',
      `${raw.companyName} saved to directory.`
    );
  }

  protected confirmDelete(): void {
    const target = this.deleteTarget();
    if (!target) return;
    this.store.deleteParty(target.id);
    this.deleteTarget.set(null);
    this.toast.info('Partner removed', `${target.companyName} removed.`);
  }
}
