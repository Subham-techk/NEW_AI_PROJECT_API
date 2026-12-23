import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { AppIconComponent } from '../app-icon/app-icon.component';

@Component({
  selector: 'app-confirm-dialog',
  standalone: true,
  imports: [AppIconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (open()) {
      <div class="confirm-overlay" (click)="cancelled.emit()" role="presentation">
        <div class="confirm-card" (click)="$event.stopPropagation()" role="alertdialog" aria-modal="true">
          <div class="confirm-icon">
            <app-icon name="alert-triangle" [size]="22" />
          </div>
          <h3 class="confirm-title">{{ title() }}</h3>
          <p class="confirm-message">{{ message() }}</p>
          <div class="confirm-actions">
            <button type="button" class="btn btn-secondary" (click)="cancelled.emit()">Cancel</button>
            <button type="button" class="btn btn-danger-soft" (click)="confirmed.emit()">
              {{ confirmLabel() }}
            </button>
          </div>
        </div>
      </div>
    }
  `,
  styles: [
    `
      .confirm-overlay {
        position: fixed;
        inset: 0;
        z-index: 1100;
        background: rgba(90, 97, 106, 0.3);
        backdrop-filter: blur(2px);
        display: flex;
        align-items: center;
        justify-content: center;
        padding: 16px;
      }
      .confirm-card {
        width: 100%;
        max-width: 400px;
        background: var(--bg-surface);
        border: 1px solid var(--border-color);
        border-radius: var(--radius-xl);
        padding: 24px;
        box-shadow: var(--shadow-lg);
      }
      .confirm-icon {
        width: 42px;
        height: 42px;
        border-radius: var(--radius-md);
        background: var(--danger-bg);
        color: var(--danger-text);
        border: 1px solid var(--danger-border);
        display: flex;
        align-items: center;
        justify-content: center;
        margin-bottom: 14px;
      }
      .confirm-title {
        font-size: 16px;
        font-weight: 600;
        color: var(--text-primary);
      }
      .confirm-message {
        margin-top: 6px;
        font-size: 13.5px;
        color: var(--text-secondary);
        line-height: 1.5;
      }
      .confirm-actions {
        margin-top: 20px;
        display: flex;
        justify-content: flex-end;
        gap: 10px;
      }
    `
  ]
})
export class ConfirmDialogComponent {
  readonly open = input.required<boolean>();
  readonly title = input<string>('Confirm removal');
  readonly message = input<string>('Are you sure you want to delete this record? This action cannot be undone.');
  readonly confirmLabel = input<string>('Delete');
  readonly confirmed = output<void>();
  readonly cancelled = output<void>();
}
