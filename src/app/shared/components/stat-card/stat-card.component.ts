import { ChangeDetectionStrategy, Component, input } from '@angular/core';
import { AppIconComponent, IconName } from '../app-icon/app-icon.component';

@Component({
  selector: 'app-stat-card',
  standalone: true,
  imports: [AppIconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="erp-card erp-card-hover stat-card">
      <div class="stat-top">
        <div>
          <span class="stat-label">{{ label() }}</span>
          <div class="stat-value tabular-nums">{{ value() }}</div>
        </div>
        <div class="stat-icon" [class]="'accent-' + accent()">
          <app-icon [name]="icon()" [size]="20" />
        </div>
      </div>

      @if (delta() || subtitle()) {
        <div class="stat-footer">
          @if (delta()) {
            <span class="stat-delta" [class.positive]="deltaPositive()" [class.negative]="!deltaPositive()">
              <app-icon [name]="deltaPositive() ? 'trending-up' : 'trending-down'" [size]="13" />
              {{ delta() }}
            </span>
          }
          @if (subtitle()) {
            <span class="stat-sub">{{ subtitle() }}</span>
          }
        </div>
      }
    </div>
  `,
  styles: [
    `
      .stat-card {
        padding: 18px 20px;
        display: flex;
        flex-direction: column;
        gap: 12px;
      }
      .stat-top {
        display: flex;
        align-items: flex-start;
        justify-content: space-between;
        gap: 12px;
      }
      .stat-label {
        display: block;
        font-size: 12.5px;
        font-weight: 500;
        color: var(--text-muted);
      }
      .stat-value {
        margin-top: 6px;
        font-size: 24px;
        font-weight: 700;
        letter-spacing: -0.02em;
        color: var(--text-primary);
        line-height: 1.15;
      }
      .stat-icon {
        width: 40px;
        height: 40px;
        border-radius: var(--radius-md);
        display: flex;
        align-items: center;
        justify-content: center;
        flex-shrink: 0;
      }
      .accent-blue {
        background: var(--primary-50);
        color: var(--primary-600);
        border: 1px solid var(--primary-100);
      }
      .accent-green {
        background: var(--success-bg);
        color: var(--success-text);
        border: 1px solid var(--success-border);
      }
      .accent-amber {
        background: var(--warning-bg);
        color: var(--warning-text);
        border: 1px solid var(--warning-border);
      }
      .accent-slate {
        background: var(--bg-subtle);
        color: var(--text-secondary);
        border: 1px solid var(--border-color);
      }
      .accent-red {
        background: var(--danger-bg);
        color: var(--danger-text);
        border: 1px solid var(--danger-border);
      }
      .stat-footer {
        display: flex;
        align-items: center;
        gap: 8px;
        flex-wrap: wrap;
      }
      .stat-delta {
        display: inline-flex;
        align-items: center;
        gap: 4px;
        padding: 2px 7px;
        border-radius: var(--radius-full);
        font-size: 11.5px;
        font-weight: 600;
      }
      .stat-delta.positive {
        background: var(--success-bg);
        color: var(--success-text);
      }
      .stat-delta.negative {
        background: var(--danger-bg);
        color: var(--danger-text);
      }
      .stat-sub {
        font-size: 12px;
        color: var(--text-muted);
      }
    `
  ]
})
export class StatCardComponent {
  readonly label = input.required<string>();
  readonly value = input.required<string | number>();
  readonly icon = input.required<IconName>();
  readonly accent = input<'blue' | 'green' | 'amber' | 'slate' | 'red'>('blue');
  readonly delta = input<string | undefined>(undefined);
  readonly deltaPositive = input<boolean>(true);
  readonly subtitle = input<string | undefined>(undefined);
}
