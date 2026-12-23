import { ChangeDetectionStrategy, Component, HostListener, input, output } from '@angular/core';
import { AppIconComponent } from '../app-icon/app-icon.component';

@Component({
  selector: 'app-modal-drawer',
  standalone: true,
  imports: [AppIconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (open()) {
      <div class="overlay" (click)="onBackdropClick()" role="presentation">
        <div
          class="panel"
          [class.panel-modal]="mode() === 'modal'"
          [class.panel-drawer]="mode() === 'drawer'"
          [style.max-width]="maxWidth()"
          (click)="$event.stopPropagation()"
          role="dialog"
          aria-modal="true"
        >
          <div class="panel-header">
            <div>
              <h2 class="panel-title">{{ title() }}</h2>
              @if (subtitle()) {
                <p class="panel-subtitle">{{ subtitle() }}</p>
              }
            </div>
            <button type="button" class="btn btn-ghost btn-icon" (click)="closed.emit()" aria-label="Close panel">
              <app-icon name="x" [size]="18" />
            </button>
          </div>

          <div class="panel-body">
            <ng-content />
          </div>

          @if (hasFooter()) {
            <div class="panel-footer">
              <ng-content select="[modal-footer]" />
            </div>
          }
        </div>
      </div>
    }
  `,
  styles: [
    `
      .overlay {
        position: fixed;
        inset: 0;
        z-index: 1000;
        background: rgba(90, 97, 106, 0.28);
        backdrop-filter: blur(2px);
        display: flex;
        justify-content: flex-end;
        align-items: stretch;
        animation: fadeIn 200ms var(--ease-standard);
      }
      .overlay:has(.panel-modal) {
        justify-content: center;
        align-items: center;
        padding: 20px;
      }
      .panel {
        background: var(--bg-surface);
        width: 100%;
        display: flex;
        flex-direction: column;
        box-shadow: var(--shadow-lg);
        border-left: 1px solid var(--border-color);
      }
      .panel-drawer {
        height: 100%;
        animation: slideInRight 250ms var(--ease-standard);
      }
      .panel-modal {
        max-height: 90vh;
        border-radius: var(--radius-xl);
        border: 1px solid var(--border-color);
        animation: scaleIn 220ms var(--ease-standard);
      }
      .panel-header {
        display: flex;
        align-items: flex-start;
        justify-content: space-between;
        gap: 12px;
        padding: 18px 22px;
        border-bottom: 1px solid var(--border-subtle);
      }
      .panel-title {
        font-size: 16.5px;
        font-weight: 600;
        color: var(--text-primary);
      }
      .panel-subtitle {
        margin-top: 3px;
        font-size: 12.5px;
        color: var(--text-muted);
      }
      .panel-body {
        padding: 20px 22px;
        overflow-y: auto;
        flex: 1;
      }
      .panel-footer {
        display: flex;
        align-items: center;
        justify-content: flex-end;
        gap: 10px;
        padding: 14px 22px;
        border-top: 1px solid var(--border-subtle);
        background: var(--bg-app);
      }
      @keyframes fadeIn {
        from { opacity: 0; }
        to { opacity: 1; }
      }
      @keyframes slideInRight {
        from { transform: translateX(28px); opacity: 0.6; }
        to { transform: translateX(0); opacity: 1; }
      }
      @keyframes scaleIn {
        from { transform: scale(0.97); opacity: 0; }
        to { transform: scale(1); opacity: 1; }
      }
    `
  ]
})
export class ModalDrawerComponent {
  readonly open = input.required<boolean>();
  readonly title = input.required<string>();
  readonly subtitle = input<string | undefined>(undefined);
  readonly mode = input<'drawer' | 'modal'>('drawer');
  readonly maxWidth = input<string>('560px');
  readonly hasFooter = input<boolean>(true);
  readonly closed = output<void>();

  @HostListener('document:keydown.escape')
  onEscape(): void {
    if (this.open()) {
      this.closed.emit();
    }
  }

  protected onBackdropClick(): void {
    this.closed.emit();
  }
}
