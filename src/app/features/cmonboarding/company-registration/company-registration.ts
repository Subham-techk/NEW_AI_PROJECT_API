import { Component, inject, signal } from '@angular/core';
import {
  AbstractControl,
  FormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  Validators
} from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { RegisterCompanyRequest, toApiFailure } from '../../../core/models/api.models';
import { AuthService } from '../../../core/services/auth.service';
import { AppIconComponent } from '../../../shared/components/app-icon/app-icon.component';
import {
  SearchableSelectComponent,
  SelectOption
} from '../../../shared/components/searchable-select/searchable-select.component';

const toOptions = (values: string[]): SelectOption[] => values.map((v) => ({ value: v, label: v }));

/** 15-character GSTIN, e.g. 19ABCDE1234F1Z5 (checked case-insensitively). */
const GSTIN_PATTERN = /^[0-9]{2}[A-Za-z]{5}[0-9]{4}[A-Za-z][1-9A-Za-z][Zz][0-9A-Za-z]$/;
/** 10-character PAN, e.g. ABCDE1234F (checked case-insensitively). */
const PAN_PATTERN = /^[A-Za-z]{5}[0-9]{4}[A-Za-z]$/;

/** Same rules the API enforces, so most mistakes are caught before sending. */
function strongPassword(control: AbstractControl): ValidationErrors | null {
  const value = String(control.value ?? '');
  if (!value) return null;
  const strong = value.length >= 8 && /[a-z]/.test(value) && /[A-Z]/.test(value) && /[0-9]/.test(value);
  return strong ? null : { weakPassword: true };
}

const blankToNull = (value: string | null | undefined): string | null => {
  const trimmed = (value ?? '').trim();
  return trimmed ? trimmed : null;
};

@Component({
  selector: 'app-company-registration',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink, AppIconComponent, SearchableSelectComponent],
  templateUrl: './company-registration.html',
  styleUrl: './company-registration.scss'
})
export class CompanyRegistration {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly submitting = signal<boolean>(false);
  /** Message and details returned by the API when registration is refused. */
  protected readonly serverError = signal<{ message: string; errors: string[] } | null>(null);

  protected readonly businessTypeOptions = toOptions([
    'Transport',
    'Logistics',
    'Manufacturing',
    'Trading',
    'Other'
  ]);

  protected readonly countryOptions = toOptions(['India']);

  protected readonly stateOptions = toOptions([
    'Andhra Pradesh',
    'Arunachal Pradesh',
    'Assam',
    'Bihar',
    'Chhattisgarh',
    'Goa',
    'Gujarat',
    'Haryana',
    'Himachal Pradesh',
    'Jharkhand',
    'Karnataka',
    'Kerala',
    'Madhya Pradesh',
    'Maharashtra',
    'Manipur',
    'Meghalaya',
    'Mizoram',
    'Nagaland',
    'Odisha',
    'Punjab',
    'Rajasthan',
    'Sikkim',
    'Tamil Nadu',
    'Telangana',
    'Tripura',
    'Uttar Pradesh',
    'Uttarakhand',
    'West Bengal',
    'Andaman and Nicobar Islands',
    'Chandigarh',
    'Dadra and Nagar Haveli and Daman and Diu',
    'Delhi',
    'Jammu and Kashmir',
    'Ladakh',
    'Lakshadweep',
    'Puducherry'
  ]);

  readonly companyForm = this.fb.nonNullable.group(
    {
      // Company Details
      companyName: ['', [Validators.required, Validators.maxLength(200)]],
      businessType: ['', Validators.required],
      companyEmail: ['', [Validators.required, Validators.email]],
      contactNumber: ['', [Validators.required, Validators.pattern(/^[6-9]\d{9}$/)]],
      gstNumber: ['', Validators.pattern(GSTIN_PATTERN)],
      panNumber: ['', Validators.pattern(PAN_PATTERN)],

      // Address Details
      address: ['', [Validators.required, Validators.maxLength(500)]],
      country: ['India', Validators.required],
      state: ['', Validators.required],
      city: ['', [Validators.required, Validators.maxLength(100)]],
      pinCode: ['', [Validators.required, Validators.pattern(/^\d{6}$/)]],

      // Admin Details
      adminName: ['', [Validators.required, Validators.maxLength(150)]],
      adminEmail: ['', [Validators.required, Validators.email]],
      password: ['', [Validators.required, strongPassword]],
      confirmPassword: ['', Validators.required],

      terms: [false, Validators.requiredTrue]
    },
    { validators: CompanyRegistration.passwordMatchValidator }
  );

  static passwordMatchValidator(control: AbstractControl): ValidationErrors | null {
    const password = control.get('password')?.value;
    const confirmPassword = control.get('confirmPassword')?.value;

    if (password && confirmPassword && password !== confirmPassword) {
      return { passwordMismatch: true };
    }

    return null;
  }

  /** True once the user has touched a control that is still invalid. */
  protected showError(name: string): boolean {
    const control = this.companyForm.get(name);
    return !!control && control.touched && control.invalid;
  }

  onSubmit(): void {
    if (this.companyForm.invalid) {
      this.companyForm.markAllAsTouched();
      return;
    }
    if (this.submitting()) {
      return;
    }

    const form = this.companyForm.getRawValue();
    const request: RegisterCompanyRequest = {
      companyName: form.companyName.trim(),
      businessType: blankToNull(form.businessType),
      companyEmail: blankToNull(form.companyEmail),
      mobile: blankToNull(form.contactNumber),
      gstNumber: blankToNull(form.gstNumber)?.toUpperCase() ?? null,
      panNumber: blankToNull(form.panNumber)?.toUpperCase() ?? null,
      address: blankToNull(form.address),
      country: blankToNull(form.country),
      state: blankToNull(form.state),
      city: blankToNull(form.city),
      pincode: blankToNull(form.pinCode),
      adminFullName: form.adminName.trim(),
      email: form.adminEmail.trim(),
      password: form.password
    };

    this.serverError.set(null);
    this.submitting.set(true);

    this.auth.registerCompany(request).subscribe({
      next: (company) => {
        this.submitting.set(false);
        this.router.navigate(['/login'], { queryParams: { registered: company.adminEmail } });
      },
      error: (error: unknown) => {
        this.submitting.set(false);
        const failure = toApiFailure(error);
        this.serverError.set({ message: failure.message, errors: failure.errors });
      }
    });
  }
}
