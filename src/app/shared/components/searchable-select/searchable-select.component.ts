import {
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  HostListener,
  computed,
  effect,
  forwardRef,
  inject,
  input,
  output,
  signal,
  viewChild
} from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';
import { AppIconComponent } from '../app-icon/app-icon.component';

export interface SelectOption {
  value: string;
  label: string;
  sublabel?: string;
}

interface PanelCoords {
  top: number | null;
  bottom: number | null;
  left: number;
  width: number;
  openUpward: boolean;
}

@Component({
  selector: 'app-select',
  standalone: true,
  imports: [AppIconComponent],
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => SearchableSelectComponent),
      multi: true
    }
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div
      #comboboxWrap
      class="ss-combobox"
      [class.compact]="compact()"
      [class.open]="isOpen()"
      [class.disabled]="isDisabled()"
    >
      <input
        #comboInput
        type="text"
        class="ss-input"
        role="combobox"
        autocomplete="off"
        [disabled]="isDisabled()"
        [value]="displayText()"
        [placeholder]="isOpen() ? searchPlaceholder() : placeholder()"
        [attr.aria-expanded]="isOpen()"
        aria-autocomplete="list"
        aria-haspopup="listbox"
        (focus)="onInputFocus()"
        (mouseup)="onInputMouseUp($event)"
        (input)="onInputChange($any($event.target).value)"
        (keydown)="onInputKeydown($event)"
      />

      @if (isOpen() && searchText() && !isDisabled()) {
        <button
          type="button"
          class="ss-inline-btn"
          tabindex="-1"
          (mousedown)="$event.preventDefault()"
          (click)="clearSearch()"
          aria-label="Clear search"
        >
          <app-icon name="x" [size]="13" />
        </button>
      }

      <button
        type="button"
        class="ss-inline-btn ss-caret-btn"
        tabindex="-1"
        [disabled]="isDisabled()"
        (mousedown)="$event.preventDefault()"
        (click)="toggleDropdown()"
        aria-label="Toggle options"
      >
        <span class="ss-caret" [class.rotated]="isOpen()">
          <app-icon name="chevron-down" [size]="15" />
        </span>
      </button>
    </div>

    @if (isOpen()) {
      <div
        class="ss-panel"
        [class.upward]="panelCoords().openUpward"
        [style.top.px]="panelCoords().top"
        [style.bottom.px]="panelCoords().bottom"
        [style.left.px]="panelCoords().left"
        [style.width.px]="panelCoords().width"
        (mousedown)="$event.preventDefault()"
        (click)="$event.stopPropagation()"
      >
        <div class="ss-options-list" role="listbox">
          @if (filteredOptions().length === 0) {
            <div class="ss-empty">No matching options for "{{ searchText() }}"</div>
          } @else {
            @for (opt of filteredOptions(); track opt.value; let idx = $index) {
              <button
                type="button"
                role="option"
                class="ss-option"
                [class.selected]="opt.value === activeValue()"
                [class.highlighted]="idx === highlightedIndex()"
                [attr.aria-selected]="opt.value === activeValue()"
                (mouseenter)="highlightedIndex.set(idx)"
                (click)="selectOption(opt)"
              >
                <span class="ss-opt-copy">
                  <span class="ss-opt-label">{{ opt.label }}</span>
                  @if (opt.sublabel) {
                    <span class="ss-opt-sub">{{ opt.sublabel }}</span>
                  }
                </span>
                @if (opt.value === activeValue()) {
                  <app-icon name="check" [size]="14" class="ss-check" />
                }
              </button>
            }
          }
        </div>
      </div>
    }
  `,
  styles: [
    `
      :host {
        display: block;
        width: 100%;
        position: relative;
      }
      :host(.ng-invalid.ng-touched) .ss-combobox {
        border-color: #f87171;
      }
      .ss-combobox {
        width: 100%;
        height: 38px;
        padding: 0 6px 0 12px;
        border: 1px solid var(--border-color);
        border-radius: var(--radius-md);
        background: var(--bg-surface);
        display: flex;
        align-items: center;
        gap: 4px;
        transition: border-color var(--transition-fast), box-shadow var(--transition-fast), background-color var(--transition-fast);
      }
      .ss-combobox.compact {
        height: 36px;
      }
      .ss-combobox:hover:not(.disabled) {
        border-color: var(--border-strong);
      }
      .ss-combobox.open {
        border-color: var(--primary-500);
        box-shadow: 0 0 0 3px rgba(59, 130, 246, 0.14);
      }
      .ss-combobox.disabled {
        opacity: 0.6;
        cursor: not-allowed;
        background: var(--bg-subtle);
      }
      .ss-input {
        flex: 1;
        min-width: 0;
        height: 100%;
        border: none;
        background: transparent;
        color: var(--text-primary);
        font-size: 13.5px;
        outline: none;
        padding: 0;
        text-overflow: ellipsis;
      }
      .ss-combobox.compact .ss-input {
        font-size: 13px;
      }
      .ss-input::placeholder {
        color: var(--text-subtle);
      }
      .ss-input:disabled {
        cursor: not-allowed;
      }
      .ss-inline-btn {
        width: 24px;
        height: 24px;
        border: none;
        border-radius: var(--radius-sm);
        background: transparent;
        color: var(--text-muted);
        display: inline-flex;
        align-items: center;
        justify-content: center;
        cursor: pointer;
        flex-shrink: 0;
        padding: 0;
        transition: background-color var(--transition-fast), color var(--transition-fast);
      }
      .ss-inline-btn:hover:not(:disabled) {
        background: var(--bg-subtle);
        color: var(--text-primary);
      }
      .ss-caret {
        display: inline-flex;
        transition: transform 200ms var(--ease-standard);
      }
      .ss-caret.rotated {
        transform: rotate(180deg);
        color: var(--primary-600);
      }
      .ss-panel {
        position: fixed;
        z-index: 1500;
        background: var(--bg-surface);
        border: 1px solid var(--border-color);
        border-radius: var(--radius-lg);
        box-shadow: var(--shadow-lg);
        overflow: hidden;
        animation: ssFade 160ms var(--ease-standard);
      }
      .ss-options-list {
        max-height: 236px;
        overflow-y: auto;
        padding: 5px;
        display: flex;
        flex-direction: column;
        gap: 2px;
      }
      .ss-option {
        width: 100%;
        display: flex;
        align-items: center;
        justify-content: space-between;
        gap: 8px;
        padding: 8px 10px;
        border: none;
        border-radius: var(--radius-sm);
        background: transparent;
        text-align: left;
        cursor: pointer;
        transition: background-color var(--transition-fast), color var(--transition-fast);
      }
      .ss-option.highlighted,
      .ss-option:hover {
        background: var(--bg-subtle);
      }
      .ss-option.selected {
        background: var(--primary-50);
        color: var(--primary-700);
      }
      .ss-opt-copy {
        display: flex;
        flex-direction: column;
        min-width: 0;
      }
      .ss-opt-label {
        font-size: 13px;
        font-weight: 500;
        color: inherit;
        white-space: nowrap;
        overflow: hidden;
        text-overflow: ellipsis;
      }
      .ss-opt-sub {
        font-size: 11.5px;
        color: var(--text-muted);
        white-space: nowrap;
        overflow: hidden;
        text-overflow: ellipsis;
      }
      .ss-check {
        color: var(--primary-600);
        flex-shrink: 0;
      }
      .ss-empty {
        padding: 16px 12px;
        text-align: center;
        font-size: 12.5px;
        color: var(--text-muted);
      }
      @keyframes ssFade {
        from { opacity: 0; transform: translateY(-4px); }
        to { opacity: 1; transform: translateY(0); }
      }
    `
  ]
})
export class SearchableSelectComponent implements ControlValueAccessor {
  private readonly hostEl = inject(ElementRef<HTMLElement>);

  readonly options = input.required<SelectOption[]>();
  readonly placeholder = input<string>('Select an option...');
  readonly searchPlaceholder = input<string>('Type to filter...');
  readonly compact = input<boolean>(false);
  readonly value = input<string | undefined>(undefined);
  readonly valueChange = output<string>();

  private readonly comboboxWrap = viewChild<ElementRef<HTMLDivElement>>('comboboxWrap');
  private readonly comboInput = viewChild<ElementRef<HTMLInputElement>>('comboInput');

  protected readonly isOpen = signal<boolean>(false);
  protected readonly isFiltering = signal<boolean>(false);
  protected readonly searchText = signal<string>('');
  protected readonly highlightedIndex = signal<number>(0);
  protected readonly isDisabled = signal<boolean>(false);
  protected readonly internalValue = signal<string>('');
  protected readonly panelCoords = signal<PanelCoords>({
    top: 0,
    bottom: null,
    left: 0,
    width: 240,
    openUpward: false
  });

  private selectTextOnMouseUp = false;
  private onChange: (value: string) => void = () => {};
  private onTouched: () => void = () => {};

  constructor() {
    effect(() => {
      const boundVal = this.value();
      if (boundVal !== undefined) {
        this.internalValue.set(boundVal);
      }
    });
  }

  protected readonly activeValue = computed(() => {
    const bound = this.value();
    return bound !== undefined ? bound : this.internalValue();
  });

  protected readonly selectedOption = computed(() => {
    const val = this.activeValue();
    return this.options().find((o) => o.value === val) ?? null;
  });

  protected readonly displayText = computed(() => {
    if (this.isOpen() && this.isFiltering()) {
      return this.searchText();
    }
    return this.selectedOption()?.label ?? '';
  });

  protected readonly filteredOptions = computed(() => {
    if (!this.isFiltering()) {
      return this.options();
    }
    const q = this.searchText().trim().toLowerCase();
    if (!q) return this.options();
    return this.options().filter(
      (o) =>
        o.label.toLowerCase().includes(q) ||
        (o.sublabel ?? '').toLowerCase().includes(q) ||
        o.value.toLowerCase().includes(q)
    );
  });

  writeValue(val: string | null | undefined): void {
    this.internalValue.set(val ?? '');
  }

  registerOnChange(fn: (value: string) => void): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }

  setDisabledState(disabled: boolean): void {
    this.isDisabled.set(disabled);
  }

  @HostListener('document:click', ['$event'])
  onDocumentClick(event: MouseEvent): void {
    if (!this.isOpen()) return;
    const target = event.target as Node | null;
    if (target && !this.hostEl.nativeElement.contains(target)) {
      this.closeDropdown();
    }
  }

  @HostListener('window:resize')
  onWindowResize(): void {
    if (this.isOpen()) {
      this.updateCoords();
    }
  }

  @HostListener('window:scroll')
  onWindowScroll(): void {
    if (this.isOpen()) {
      this.updateCoords();
    }
  }

  protected onInputFocus(): void {
    if (this.isDisabled()) return;
    this.selectTextOnMouseUp = true;
    this.openDropdown();
    const el = this.comboInput()?.nativeElement;
    if (el && el.value) {
      el.select();
    }
  }

  protected onInputMouseUp(event: MouseEvent): void {
    if (this.selectTextOnMouseUp) {
      event.preventDefault();
      this.selectTextOnMouseUp = false;
    }
  }

  protected toggleDropdown(): void {
    if (this.isDisabled()) return;
    if (this.isOpen()) {
      this.closeDropdown();
    } else {
      this.comboInput()?.nativeElement.focus();
      this.openDropdown();
    }
  }

  protected openDropdown(): void {
    this.isFiltering.set(false);
    this.searchText.set('');
    const selectedIdx = this.options().findIndex((o) => o.value === this.activeValue());
    this.highlightedIndex.set(selectedIdx >= 0 ? selectedIdx : 0);
    this.updateCoords();
    this.isOpen.set(true);
  }

  protected closeDropdown(): void {
    if (!this.isOpen()) return;
    this.isOpen.set(false);
    this.isFiltering.set(false);
    this.searchText.set('');
    const el = this.comboInput()?.nativeElement;
    if (el) {
      el.value = this.selectedOption()?.label ?? '';
    }
    this.onTouched();
  }

  protected onInputChange(val: string): void {
    if (!this.isOpen()) {
      this.updateCoords();
      this.isOpen.set(true);
    }
    this.isFiltering.set(true);
    this.searchText.set(val);
    this.highlightedIndex.set(0);
  }

  protected clearSearch(): void {
    this.isFiltering.set(true);
    this.searchText.set('');
    this.highlightedIndex.set(0);
    const el = this.comboInput()?.nativeElement;
    if (el) {
      el.value = '';
      el.focus();
    }
  }

  protected selectOption(opt: SelectOption): void {
    this.internalValue.set(opt.value);
    this.onChange(opt.value);
    this.valueChange.emit(opt.value);
    this.isOpen.set(false);
    this.isFiltering.set(false);
    this.searchText.set('');
    const el = this.comboInput()?.nativeElement;
    if (el) {
      el.value = opt.label;
    }
    this.onTouched();
  }

  protected onInputKeydown(event: KeyboardEvent): void {
    const items = this.filteredOptions();
    if (event.key === 'Escape') {
      event.preventDefault();
      this.closeDropdown();
      return;
    }
    if (event.key === 'Tab') {
      this.closeDropdown();
      return;
    }
    if (event.key === 'ArrowDown') {
      event.preventDefault();
      if (!this.isOpen()) {
        this.openDropdown();
      } else {
        this.highlightedIndex.update((i) => (items.length ? (i + 1) % items.length : 0));
      }
      return;
    }
    if (event.key === 'ArrowUp') {
      event.preventDefault();
      if (!this.isOpen()) {
        this.openDropdown();
      } else {
        this.highlightedIndex.update((i) =>
          items.length ? (i - 1 + items.length) % items.length : 0
        );
      }
      return;
    }
    if (event.key === 'Enter' && this.isOpen() && items.length > 0) {
      event.preventDefault();
      const chosen = items[this.highlightedIndex()] ?? items[0];
      if (chosen) {
        this.selectOption(chosen);
      }
    }
  }

  private updateCoords(): void {
    const wrap = this.comboboxWrap()?.nativeElement;
    if (!wrap) return;
    const rect = wrap.getBoundingClientRect();
    const estimatedPanelHeight = 248;
    const spaceBelow = window.innerHeight - rect.bottom;
    const openUpward = spaceBelow < estimatedPanelHeight && rect.top > estimatedPanelHeight;
    const width = Math.max(rect.width, 200);
    const left = Math.max(8, Math.min(rect.left, window.innerWidth - width - 8));
    const top = openUpward ? null : rect.bottom + 6;
    const bottom = openUpward ? window.innerHeight - rect.top + 6 : null;
    this.panelCoords.set({ top, bottom, left, width, openUpward });
  }
}
