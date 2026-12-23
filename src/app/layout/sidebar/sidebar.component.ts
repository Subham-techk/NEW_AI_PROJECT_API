import { ChangeDetectionStrategy, Component, computed, inject, input, output } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { ModuleNavService } from '../../core/services/module-nav.service';
import { HOME_ROUTE } from '../../core/services/navigation.config';
import { TmsStoreService } from '../../core/services/tms-store.service';
import { AppIconComponent } from '../../shared/components/app-icon/app-icon.component';

/** Shows the menu of the module the user is currently in. */
@Component({
  selector: 'app-sidebar',
  standalone: true,
  imports: [RouterLink, RouterLinkActive, AppIconComponent],
  templateUrl: './sidebar.component.html',
  styleUrl: './sidebar.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class SidebarComponent {
  protected readonly store = inject(TmsStoreService);
  protected readonly nav = inject(ModuleNavService);

  readonly collapsed = input<boolean>(false);
  readonly mobileOpen = input<boolean>(false);
  readonly closeMobile = output<void>();
  readonly toggleCollapse = output<void>();

  protected readonly homeRoute = HOME_ROUTE;

  protected readonly otherModules = computed(() => {
    const activeId = this.nav.activeModule()?.id;
    return this.nav.visibleModules().filter((m) => m.id !== activeId);
  });

  protected onLinkClick(): void {
    this.closeMobile.emit();
  }
}
