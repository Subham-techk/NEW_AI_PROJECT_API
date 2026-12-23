export type NavIconName =
  | 'dashboard'
  | 'truck'
  | 'users'
  | 'building'
  | 'map-pin'
  | 'route'
  | 'clipboard-list'
  | 'layers'
  | 'fuel'
  | 'wrench'
  | 'wallet'
  | 'file-text'
  | 'bar-chart'
  | 'settings'
  | 'package';

export interface ModuleMenuItem {
  label: string;
  route: string;
  icon: NavIconName;
}

export interface AppModule {
  id: 'operations' | 'fleet' | 'parties' | 'finance' | 'analytics' | 'admin';
  label: string;
  tagline: string;
  description: string;
  icon: NavIconName;
  /** Solid accent used for the module icon tile and active markers. */
  accent: string;
  /** Light tint of the accent used for chips and hover states. */
  accentSoft: string;
  items: ModuleMenuItem[];
}

/** Home route that lists every module the signed-in role can open. */
export const HOME_ROUTE = '/home';

export const APP_MODULES: AppModule[] = [
  {
    id: 'operations',
    label: 'Trips & Dispatch',
    tagline: 'Bookings and lanes',
    description: 'Book loads, assign vehicles and drivers, and follow every trip to delivery.',
    icon: 'route',
    accent: '#0d8bc4',
    accentSoft: '#e5f4fb',
    items: [
      { label: 'Trips & Bookings', route: '/trips', icon: 'clipboard-list' },
      { label: 'Routes & Locations', route: '/routes', icon: 'map-pin' }
    ]
  },
  {
    id: 'fleet',
    label: 'Fleet & Resources',
    tagline: 'Vehicles and drivers',
    description: 'Vehicles, drivers, compliance dates, fuel logs and workshop jobs in one place.',
    icon: 'truck',
    accent: '#ea580c',
    accentSoft: '#fff0e6',
    items: [
      { label: 'Fleet Management', route: '/fleet', icon: 'layers' },
      { label: 'Vehicle Management', route: '/vehicles', icon: 'truck' },
      { label: 'Driver Management', route: '/drivers', icon: 'users' },
      { label: 'Fuel & Maintenance', route: '/fuel-maintenance', icon: 'fuel' }
    ]
  },
  {
    id: 'parties',
    label: 'Customers & Vendors',
    tagline: 'Business directory',
    description: 'Shipper customers, carriers and vendors with contacts and payment terms.',
    icon: 'building',
    accent: '#7c3aed',
    accentSoft: '#f1eaff',
    items: [
      { label: 'All Directory', route: '/parties', icon: 'building' },
      { label: 'Shipper Customers', route: '/parties/customers', icon: 'users' },
      { label: 'Carriers & Vendors', route: '/parties/vendors', icon: 'package' }
    ]
  },
  {
    id: 'finance',
    label: 'Finance & Billing',
    tagline: 'Ledger and invoices',
    description: 'Record income and expenses, raise invoices and track customer payments.',
    icon: 'wallet',
    accent: '#059669',
    accentSoft: '#e3f7ef',
    items: [
      { label: 'Expenses & Income', route: '/finance/ledger', icon: 'wallet' },
      { label: 'Invoices & Payments', route: '/finance/invoices', icon: 'file-text' }
    ]
  },
  {
    id: 'analytics',
    label: 'Analytics & Reports',
    tagline: 'KPIs and exports',
    description: 'Live operational dashboard, performance reports and CSV exports.',
    icon: 'bar-chart',
    accent: '#db2777',
    accentSoft: '#fde8f2',
    items: [
      { label: 'Dashboard & Analytics', route: '/dashboard', icon: 'dashboard' },
      { label: 'Reports & Exports', route: '/reports', icon: 'bar-chart' }
    ]
  },
  {
    id: 'admin',
    label: 'Administration',
    tagline: 'Company setup',
    description: 'Company profile, currency, units, tax defaults and alert preferences.',
    icon: 'settings',
    accent: '#94795a',
    accentSoft: '#f5efe7',
    items: [{ label: 'System Settings', route: '/settings', icon: 'settings' }]
  }
];
