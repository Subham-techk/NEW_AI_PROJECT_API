import { Routes } from '@angular/router';

export const COMPANY_REGISTRATION_ROUTES: Routes = [
  {
    path: '',
    loadComponent: () =>
      import('./company-registration').then(m => m.CompanyRegistration)
  }
];