import { CommonModule } from '@angular/common';
import {
  ChangeDetectionStrategy,
  Component,
  ContentChildren,
  Directive,
  QueryList,
  TemplateRef,
  computed,
  effect,
  inject,
  input,
  signal
} from '@angular/core';
import { AppIconComponent } from '../app-icon/app-icon.component';

export interface TableColumn<T = unknown> {
  key: string;
  label: string;
  sortable?: boolean;
  align?: 'left' | 'right' | 'center';
  width?: string;
  valueFn?: (row: T) => string | number;
}

@Directive({
  selector: 'ng-template[appCell]',
  standalone: true
})
export class AppCellDirective {
  readonly appCell = input.required<string>();
  readonly template = inject(TemplateRef<unknown>);
}

@Component({
  selector: 'app-data-table',
  standalone: true,
  imports: [CommonModule, AppIconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="table-container">
      <div class="table-scroll">
        <table class="erp-table">
          <thead>
            <tr>
              @for (col of columns(); track col.key) {
                <th
                  [style.width]="col.width ?? null"
                  [class.align-right]="col.align === 'right'"
                  [class.align-center]="col.align === 'center'"
                  [class.sortable]="col.sortable"
                  (click)="col.sortable ? toggleSort(col.key) : null"
                >
                  <span class="th-inner">
                    <span>{{ col.label }}</span>
                    @if (col.sortable) {
                      <span class="sort-indicator" [class.active]="sortKey() === col.key">
                        {{ sortKey() === col.key ? (sortDirection() === 'asc' ? '↑' : '↓') : '↕' }}
                      </span>
                    }
                  </span>
                </th>
              }
            </tr>
          </thead>
          <tbody>
            @if (pagedRows().length === 0) {
              <tr>
                <td [attr.colspan]="columns().length" class="empty-cell">
                  <div class="empty-state">
                    <div class="empty-icon">
                      <app-icon name="search" [size]="20" />
                    </div>
                    <div class="empty-title">{{ emptyTitle() }}</div>
                    <p class="empty-subtitle">{{ emptySubtitle() }}</p>
                  </div>
                </td>
              </tr>
            } @else {
              @for (row of pagedRows(); track trackByRow($index, row)) {
                <tr class="data-row">
                  @for (col of columns(); track col.key) {
                    <td
                      [class.align-right]="col.align === 'right'"
                      [class.align-center]="col.align === 'center'"
                    >
                      @if (getTemplate(col.key); as tpl) {
                        <ng-container
                          *ngTemplateOutlet="tpl; context: { $implicit: row, row: row }"
                        ></ng-container>
                      } @else {
                        <span>{{ resolveCellValue(row, col) }}</span>
                      }
                    </td>
                  }
                </tr>
              }
            }
          </tbody>
        </table>
      </div>

      @if (sortedRows().length > pageSize()) {
        <div class="table-pagination">
          <div class="pagination-info tabular-nums">
            Showing {{ pageStart() }}–{{ pageEnd() }} of {{ sortedRows().length }} records
          </div>
          <div class="pagination-controls">
            <button
              type="button"
              class="btn btn-secondary btn-sm"
              [disabled]="currentPage() <= 1"
              (click)="setPage(currentPage() - 1)"
            >
              <app-icon name="chevron-left" [size]="14" />
              Prev
            </button>
            <span class="page-indicator tabular-nums">Page {{ currentPage() }} / {{ totalPages() }}</span>
            <button
              type="button"
              class="btn btn-secondary btn-sm"
              [disabled]="currentPage() >= totalPages()"
              (click)="setPage(currentPage() + 1)"
            >
              Next
              <app-icon name="chevron-right" [size]="14" />
            </button>
          </div>
        </div>
      }
    </div>
  `,
  styles: [
    `
      .table-container {
        width: 100%;
      }
      .table-scroll {
        width: 100%;
        overflow-x: auto;
      }
      .erp-table {
        width: 100%;
        border-collapse: collapse;
        text-align: left;
      }
      .erp-table thead th {
        padding: 11px 16px;
        font-size: 11.5px;
        font-weight: 600;
        text-transform: uppercase;
        letter-spacing: 0.04em;
        color: var(--text-muted);
        background: var(--bg-app);
        border-bottom: 1px solid var(--border-color);
        white-space: nowrap;
        user-select: none;
      }
      .erp-table thead th.sortable {
        cursor: pointer;
        transition: color var(--transition-fast), background-color var(--transition-fast);
      }
      .erp-table thead th.sortable:hover {
        color: var(--text-primary);
        background: var(--bg-subtle);
      }
      .th-inner {
        display: inline-flex;
        align-items: center;
        gap: 6px;
      }
      .sort-indicator {
        font-size: 11px;
        color: var(--text-subtle);
      }
      .sort-indicator.active {
        color: var(--primary-600);
      }
      .erp-table tbody td {
        padding: 13px 16px;
        font-size: 13.5px;
        color: var(--text-primary);
        border-bottom: 1px solid var(--border-subtle);
        vertical-align: middle;
      }
      .data-row {
        transition: background-color var(--transition-fast);
      }
      .data-row:hover {
        background-color: #f8fbff;
      }
      .erp-table tbody tr:last-child td {
        border-bottom: none;
      }
      .align-right {
        text-align: right !important;
      }
      .align-center {
        text-align: center !important;
      }
      .empty-cell {
        padding: 40px 16px !important;
      }
      .empty-state {
        display: flex;
        flex-direction: column;
        align-items: center;
        text-align: center;
        gap: 6px;
      }
      .empty-icon {
        width: 40px;
        height: 40px;
        border-radius: var(--radius-md);
        background: var(--bg-subtle);
        color: var(--text-muted);
        display: flex;
        align-items: center;
        justify-content: center;
        margin-bottom: 4px;
      }
      .empty-title {
        font-size: 14px;
        font-weight: 600;
        color: var(--text-primary);
      }
      .empty-subtitle {
        font-size: 13px;
        color: var(--text-muted);
      }
      .table-pagination {
        display: flex;
        align-items: center;
        justify-content: space-between;
        gap: 12px;
        padding: 12px 16px;
        border-top: 1px solid var(--border-subtle);
        flex-wrap: wrap;
      }
      .pagination-info {
        font-size: 12.5px;
        color: var(--text-muted);
      }
      .pagination-controls {
        display: flex;
        align-items: center;
        gap: 8px;
      }
      .page-indicator {
        font-size: 12.5px;
        color: var(--text-secondary);
        padding: 0 6px;
      }
    `
  ]
})
export class DataTableComponent<T extends Record<string, any> = Record<string, any>> {
  readonly rows = input.required<T[]>();
  readonly columns = input.required<TableColumn<T>[]>();
  readonly pageSize = input<number>(8);
  readonly emptyTitle = input<string>('No matching records');
  readonly emptySubtitle = input<string>('Try adjusting your filters or create a new entry.');

  @ContentChildren(AppCellDirective)
  private cellTemplates?: QueryList<AppCellDirective>;

  protected readonly sortKey = signal<string | null>(null);
  protected readonly sortDirection = signal<'asc' | 'desc'>('asc');
  protected readonly currentPage = signal<number>(1);

  constructor() {
    effect(() => {
      // Reset to page 1 when underlying row list changes length
      this.rows();
      const maxPage = Math.max(1, Math.ceil(this.rows().length / this.pageSize()));
      if (this.currentPage() > maxPage) {
        this.currentPage.set(1);
      }
    });
  }

  protected readonly sortedRows = computed(() => {
    const data = [...this.rows()];
    const key = this.sortKey();
    if (!key) return data;
    const col = this.columns().find((c) => c.key === key);
    const dir = this.sortDirection() === 'asc' ? 1 : -1;

    return data.sort((a, b) => {
      const av = col?.valueFn ? col.valueFn(a) : a[key];
      const bv = col?.valueFn ? col.valueFn(b) : b[key];
      if (typeof av === 'number' && typeof bv === 'number') {
        return (av - bv) * dir;
      }
      return String(av ?? '').localeCompare(String(bv ?? '')) * dir;
    });
  });

  protected readonly totalPages = computed(() =>
    Math.max(1, Math.ceil(this.sortedRows().length / this.pageSize()))
  );

  protected readonly pagedRows = computed(() => {
    const start = (this.currentPage() - 1) * this.pageSize();
    return this.sortedRows().slice(start, start + this.pageSize());
  });

  protected readonly pageStart = computed(() =>
    this.sortedRows().length === 0 ? 0 : (this.currentPage() - 1) * this.pageSize() + 1
  );

  protected readonly pageEnd = computed(() =>
    Math.min(this.sortedRows().length, this.currentPage() * this.pageSize())
  );

  protected toggleSort(key: string): void {
    if (this.sortKey() === key) {
      this.sortDirection.update((d) => (d === 'asc' ? 'desc' : 'asc'));
    } else {
      this.sortKey.set(key);
      this.sortDirection.set('asc');
    }
    this.currentPage.set(1);
  }

  protected setPage(page: number): void {
    const clamped = Math.min(Math.max(1, page), this.totalPages());
    this.currentPage.set(clamped);
  }

  protected getTemplate(key: string): TemplateRef<unknown> | null {
    const match = this.cellTemplates?.find((item) => item.appCell() === key);
    return match ? match.template : null;
  }

  protected resolveCellValue(row: T, col: TableColumn<T>): unknown {
    return col.valueFn ? col.valueFn(row) : row[col.key];
  }

  protected trackByRow(index: number, row: T): unknown {
    return row['id'] ?? index;
  }
}
