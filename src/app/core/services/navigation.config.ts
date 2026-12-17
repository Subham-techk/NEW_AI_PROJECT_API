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
  | 'settings';

export interface NavChildItem {
  label: string;
  route: string;
  badge?: string;
}

export interface NavMenuItem {
  id: string;
  label: string;
  icon: NavIconName;
  route?: string;
  children?: NavChildItem[];
}

export interface NavSection {
  title: string;
  items: NavMenuItem[];
}

export const SIDEBAR_NAVIGATION: NavSection[] = [
  {
    title: 'Overview',
    items: [
      {
        id: 'dashboard',
        label: 'Dashboard & Analytics',
        icon: 'dashboard',
        route: '/dashboard'
      }
    ]
  },
  {
    title: 'Transport Operations',
    items: [
      {
        id: 'trips-group',
        label: 'Trips & Dispatch',
        icon: 'route',
        children: [
          { label: 'Trips & Bookings', route: '/trips' },
          { label: 'Routes & Locations', route: '/routes' }
        ]
      },
      {
        id: 'fleet-group',
        label: 'Fleet & Resources',
        icon: 'truck',
        children: [
          { label: 'Fleet Management', route: '/fleet' },
          { label: 'Vehicle Management', route: '/vehicles' },
          { label: 'Driver Management', route: '/drivers' },
          { label: 'Fuel & Maintenance', route: '/fuel-maintenance' }
        ]
      },
      {
        id: 'parties-group',
        label: 'Customers & Vendors',
        icon: 'building',
        children: [
          { label: 'All Directory', route: '/parties' },
          { label: 'Shipper Customers', route: '/parties/customers' },
          { label: 'Carriers & Vendors', route: '/parties/vendors' }
        ]
      }
    ]
  },
  {
    title: 'Finance & Control',
    items: [
      {
        id: 'finance-group',
        label: 'Financial Operations',
        icon: 'wallet',
        children: [
          { label: 'Expenses & Income', route: '/finance/ledger' },
          { label: 'Invoices & Payments', route: '/finance/invoices' }
        ]
      },
      {
        id: 'admin-group',
        label: 'Reports & Settings',
        icon: 'bar-chart',
        children: [
          { label: 'Reports & Exports', route: '/reports' },
          { label: 'System Settings', route: '/settings' }
        ]
      }
    ]
  }
];
