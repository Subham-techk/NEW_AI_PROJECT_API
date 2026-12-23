import { Routes } from '@angular/router';
import { authGuard, guestGuard, roleGuard } from './core/guards/auth.guard';
import { ShellComponent } from './layout/shell/shell.component';

export const routes: Routes = [
  {
    path: 'company-registration',
    loadChildren: () =>
      import('./features/cmonboarding/company-registration/company-registration.routes')
        .then(m => m.COMPANY_REGISTRATION_ROUTES)
  },
  {
    path: 'login',
    title: 'Sign In · Meridian TMS',
    canActivate: [guestGuard],
    loadComponent: () =>
      import('./features/auth/login.component').then((m) => m.LoginComponent)
  },
  {
    path: '',
    component: ShellComponent,
    canActivate: [authGuard],
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'home' },
      {
        path: 'home',
        title: 'Modules · Meridian TMS',
        loadComponent: () =>
          import('./features/home/home.component').then((m) => m.HomeComponent)
      },
      {
        path: 'dashboard',
        title: 'Dashboard & Analytics · Meridian TMS',
        canActivate: [roleGuard],
        data: { roles: ['Admin', 'Dispatcher', 'Accountant', 'Driver'] },
        loadComponent: () =>
          import('./features/dashboard/dashboard.component').then((m) => m.DashboardComponent)
      },
      {
        path: 'trips',
        title: 'Trip & Booking Management · Meridian TMS',
        canActivate: [roleGuard],
        data: { roles: ['Admin', 'Dispatcher', 'Driver'] },
        loadComponent: () =>
          import('./features/trips/trips.component').then((m) => m.TripsComponent)
      },
      {
        path: 'routes',
        title: 'Route & Location Management · Meridian TMS',
        canActivate: [roleGuard],
        data: { roles: ['Admin', 'Dispatcher'] },
        loadComponent: () =>
          import('./features/routes-locations/routes-locations.component').then(
            (m) => m.RoutesLocationsComponent
          )
      },
      {
        path: 'fleet',
        title: 'Fleet Management · Meridian TMS',
        canActivate: [roleGuard],
        data: { roles: ['Admin', 'Dispatcher'] },
        loadComponent: () =>
          import('./features/fleet/fleet.component').then((m) => m.FleetComponent)
      },
      {
        path: 'vehicles',
        title: 'Vehicle Management · Meridian TMS',
        canActivate: [roleGuard],
        data: { roles: ['Admin', 'Dispatcher', 'Driver'] },
        loadComponent: () =>
          import('./features/vehicles/vehicles.component').then((m) => m.VehiclesComponent)
      },
      {
        path: 'drivers',
        title: 'Driver Management · Meridian TMS',
        canActivate: [roleGuard],
        data: { roles: ['Admin', 'Dispatcher'] },
        loadComponent: () =>
          import('./features/drivers/drivers.component').then((m) => m.DriversComponent)
      },
      {
        path: 'fuel-maintenance',
        title: 'Fuel & Maintenance Management · Meridian TMS',
        canActivate: [roleGuard],
        data: { roles: ['Admin', 'Dispatcher', 'Driver'] },
        loadComponent: () =>
          import('./features/fuel-maintenance/fuel-maintenance.component').then(
            (m) => m.FuelMaintenanceComponent
          )
      },
      {
        path: 'parties',
        title: 'Customer & Vendor Directory · Meridian TMS',
        canActivate: [roleGuard],
        data: { initialKind: 'All', roles: ['Admin', 'Dispatcher', 'Accountant'] },
        loadComponent: () =>
          import('./features/parties/parties.component').then((m) => m.PartiesComponent)
      },
      {
        path: 'parties/customers',
        title: 'Shipper Customers · Meridian TMS',
        canActivate: [roleGuard],
        data: { initialKind: 'Customer', roles: ['Admin', 'Dispatcher', 'Accountant'] },
        loadComponent: () =>
          import('./features/parties/parties.component').then((m) => m.PartiesComponent)
      },
      {
        path: 'parties/vendors',
        title: 'Carriers & Vendors · Meridian TMS',
        canActivate: [roleGuard],
        data: { initialKind: 'Vendor', roles: ['Admin', 'Accountant'] },
        loadComponent: () =>
          import('./features/parties/parties.component').then((m) => m.PartiesComponent)
      },
      {
        path: 'finance/ledger',
        title: 'Expense & Income Management · Meridian TMS',
        canActivate: [roleGuard],
        data: { roles: ['Admin', 'Accountant'] },
        loadComponent: () =>
          import('./features/finance-ledger/finance-ledger.component').then(
            (m) => m.FinanceLedgerComponent
          )
      },
      {
        path: 'finance/invoices',
        title: 'Invoice & Payment Management · Meridian TMS',
        canActivate: [roleGuard],
        data: { roles: ['Admin', 'Accountant'] },
        loadComponent: () =>
          import('./features/invoices/invoices.component').then((m) => m.InvoicesComponent)
      },
      {
        path: 'reports',
        title: 'Reports & Analytics · Meridian TMS',
        canActivate: [roleGuard],
        data: { roles: ['Admin', 'Accountant'] },
        loadComponent: () =>
          import('./features/reports/reports.component').then((m) => m.ReportsComponent)
      },
      {
        path: 'settings',
        title: 'System Settings · Meridian TMS',
        canActivate: [roleGuard],
        data: { roles: ['Admin'] },
        loadComponent: () =>
          import('./features/settings/settings.component').then((m) => m.SettingsComponent)
      }
    ]
  },
  { path: '**', redirectTo: 'home' }
];
