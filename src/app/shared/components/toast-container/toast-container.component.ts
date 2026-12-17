import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { ToastService } from '../../../core/services/toast.service';
import { AppIconComponent } from '../app-icon/app-icon.component';

@Component({
  selector: 'app-toast-container',
  standalone: true,
  imports: [AppIconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="toast-stack" aria-live="polite">
      @for (toast of toastService.toasts(); track toast.id) {
        <div class="toast-item" [class]="'toast-' + toast.variant">
          <div class="toast-icon">
            <app-icon
              [name]="
                toast.variant === 'success'
                  ? 'check'
                  : toast.variant === 'danger' || toast.variant === 'warning'
                    ? 'alert-triangle'
                    : 'bell'
              "
              [size]="16"
            />
          </div>
          <div class="toast-body">
            <div class="toast-title">{{ toast.title }}</div>
            @if (toast.message) {
              <div class="toast-msg">{{ toast.message }}</div>
            }
          </div>
          <button type="button" class="toast-close" (click)="toastService.dismiss(toast.id)" aria-label="Dismiss">
            <app-icon name="x" [size]="14" />
          </button>
        </div>
      }
    </div>
  `,
  styles: [
    `
      .toast-stack {
        position: fixed;
        right: 20px;
        bottom: 20px;
        z-index: 1200;
        display: flex;
        flex-direction: column;
        gap: 10px;
        max-width: 360px;
        width: calc(100vw - 32px);
        pointer-events: none;
      }
      .toast-item {
        pointer-events: auto;
        display: flex;
        align-items: flex-start;
        gap: 10px;
        padding: 12px 14px;
        background: var(--bg-surface);
        border: 1px solid var(--border-color);
        border-radius: var(--radius-lg);
        box-shadow: var(--shadow-md);
        animation: toastSlide 220ms var(--ease-standard);
      }
      .toast-icon {
        width: 28px;
        height: 28px;
        border-radius: var(--radius-sm);
        display: flex;
        align-items: center;
        justify-content: center;
        flex-shrink: 0;
      }
      .toast-success .toast-icon {
        background: var(--success-bg);
        color: var(--success-text);
      }
      .toast-info .toast-icon {
        background: var(--info-bg);
        color: var(--info-text);
      }
      .toast-warning .toast-icon {
        background: var(--warning-bg);
        color: var(--warning-text);
      }
      .toast-danger .toast-icon {
        background: var(--danger-bg);
        color: var(--danger-text);
      }
      .toast-body {
        flex: 1;
        min-width: 0;
      }
      .toast-title {
        font-size: 13px;
        font-weight: 600;
        color: var(--text-primary);
      }
      .toast-msg {
        margin-top: 2px;
        font-size: 12.5px;
        color: var(--text-muted);
      }
      .toast-close {
        border: none;
        background: transparent;
        color: var(--text-subtle);
        cursor: pointer;
        padding: 2px;
        border-radius: 4px;
      }
      .toast-close:hover {
        color: var(--text-primary);
        background: var(--bg-subtle);
      }
      @keyframes toastSlide {
        from { transform: translateY(10px); opacity: 0; }
        to { transform: translateY(0); opacity: 1; }
      }
    `
  ]
})
export class ToastContainerComponent {
  protected readonly toastService = inject(ToastService);
}
