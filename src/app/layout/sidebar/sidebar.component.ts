import { ChangeDetectionStrategy, Component, computed, effect, inject, input, output, signal } from '@angular/core';
import { NavigationEnd, Router, RouterLink, RouterLinkActive } from '@angular/router';
import { filter } from 'rxjs';
import { AuthService } from '../../core/services/auth.service';
import { NavMenuItem, NavSection, SIDEBAR_NAVIGATION } from '../../core/services/navigation.config';
import { TmsStoreService } from '../../core/services/tms-store.service';
import { AppIconComponent } from '../../shared/components/app-icon/app-icon.component';

@Component({
  selector: 'app-sidebar',
  standalone: true,
  imports: [RouterLink, RouterLinkActive, AppIconComponent],
  templateUrl: './sidebar.component.html',
  styleUrl: './sidebar.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class SidebarComponent {
  private readonly router = inject(Router);
  protected readonly store = inject(TmsStoreService);
  protected readonly auth = inject(AuthService);

  readonly collapsed = input<boolean>(false);
  readonly mobileOpen = input<boolean>(false);
  readonly closeMobile = output<void>();
  readonly toggleCollapse = output<void>();

  protected readonly visibleSections = computed<NavSection[]>(() => {
    const activeRole = this.auth.role();
    return SIDEBAR_NAVIGATION.map((sec) => {
      const items: NavMenuItem[] = [];
      for (const item of sec.items) {
        if (item.route) {
          if (this.auth.canAccessRoute(item.route, activeRole)) {
            items.push(item);
          }
        } else if (item.children) {
          const allowedChildren = item.children.filter((c) =>
            this.auth.canAccessRoute(c.route, activeRole)
          );
          if (allowedChildren.length > 0) {
            items.push({ ...item, children: allowedChildren });
          }
        }
      }
      return { ...sec, items };
    }).filter((sec) => sec.items.length > 0);
  });

  protected readonly openGroups = signal<Record<string, boolean>>({
    'trips-group': true,
    'fleet-group': true,
    'parties-group': true,
    'finance-group': true,
    'admin-group': true
  });
  protected readonly currentUrl = signal<string>(this.router.url || '/dashboard');
  protected readonly flyoutGroupId = signal<string | null>(null);

  constructor() {
    this.router.events
      .pipe(filter((e): e is NavigationEnd => e instanceof NavigationEnd))
      .subscribe((event) => {
        this.currentUrl.set(event.urlAfterRedirects);
        this.syncOpenGroupForUrl(event.urlAfterRedirects);
        this.flyoutGroupId.set(null);
      });

    effect(() => {
      if (!this.collapsed()) {
        this.flyoutGroupId.set(null);
      }
    });
  }

  protected isGroupOpen(id: string): boolean {
    return !!this.openGroups()[id];
  }

  protected isGroupActive(item: NavMenuItem): boolean {
    const url = this.currentUrl();
    if (item.route && url.startsWith(item.route)) return true;
    return !!item.children?.some((c) => url === c.route || url.startsWith(c.route + '/'));
  }

  protected toggleGroup(item: NavMenuItem): void {
    if (this.collapsed()) {
      this.flyoutGroupId.update((curr) => (curr === item.id ? null : item.id));
      return;
    }
    this.openGroups.update((map) => ({
      ...map,
      [item.id]: !map[item.id]
    }));
  }

  protected onLinkClick(): void {
    this.flyoutGroupId.set(null);
    this.closeMobile.emit();
  }

  private syncOpenGroupForUrl(url: string): void {
    for (const section of SIDEBAR_NAVIGATION) {
      for (const item of section.items) {
        if (item.children?.some((c) => url === c.route || url.startsWith(c.route + '/'))) {
          this.openGroups.update((map) => ({ ...map, [item.id]: true }));
        }
      }
    }
  }
}
