import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { ModuleNavService } from '../../core/services/module-nav.service';
import { ToastContainerComponent } from '../../shared/components/toast-container/toast-container.component';
import { HeaderComponent } from '../header/header.component';
import { SidebarComponent } from '../sidebar/sidebar.component';

@Component({
  selector: 'app-shell',
  standalone: true,
  imports: [RouterOutlet, SidebarComponent, HeaderComponent, ToastContainerComponent],
  template: `
    <div
      class="erp-shell"
      [class.sidebar-collapsed]="sidebarCollapsed()"
      [class.no-sidebar]="!nav.activeModule()"
    >
      <!-- The sidebar only exists inside a module; the home page is full width. -->
      @if (nav.activeModule()) {
        <app-sidebar
          [collapsed]="sidebarCollapsed()"
          [mobileOpen]="mobileSidebarOpen()"
          (toggleCollapse)="toggleSidebar()"
          (closeMobile)="mobileSidebarOpen.set(false)"
        />
      }

      <div class="erp-main">
        <app-header (toggleMobileSidebar)="toggleMobileSidebar()" />
        <main class="erp-content">
          <div class="erp-container">
            <router-outlet />
          </div>
        </main>
      </div>
    </div>

    <app-toast-container />
  `,
  styles: [
    `
      .erp-shell {
        min-height: 100vh;
        display: flex;
        background: var(--bg-app);
      }
      .erp-main {
        flex: 1;
        min-width: 0;
        margin-left: var(--sidebar-width);
        display: flex;
        flex-direction: column;
        transition: margin-left var(--transition-base);
      }
      .erp-shell.sidebar-collapsed .erp-main {
        margin-left: var(--sidebar-collapsed-width);
      }
      .erp-shell.no-sidebar .erp-main {
        margin-left: 0;
      }
      .erp-content {
        flex: 1;
        padding: 24px;
      }
      .erp-container {
        max-width: 1440px;
        margin: 0 auto;
        width: 100%;
      }
      @media (max-width: 1024px) {
        .erp-main,
        .erp-shell.sidebar-collapsed .erp-main {
          margin-left: 0;
        }
        .erp-content {
          padding: 16px;
        }
      }
    `
  ],
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class ShellComponent {
  protected readonly nav = inject(ModuleNavService);
  protected readonly sidebarCollapsed = signal<boolean>(false);
  protected readonly mobileSidebarOpen = signal<boolean>(false);

  protected toggleSidebar(): void {
    this.sidebarCollapsed.update((v) => !v);
  }

  protected toggleMobileSidebar(): void {
    this.mobileSidebarOpen.update((v) => !v);
  }
}
