import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';

import {
  FormBuilder,
  FormGroup,
  Validators,
  ReactiveFormsModule,
  AbstractControl,
  ValidationErrors
} from '@angular/forms';

@Component({
  selector: 'app-company-registration',
  standalone: true,
  imports: [
    CommonModule,
    ReactiveFormsModule
  ],
  templateUrl: './company-registration.html',
  styleUrl: './company-registration.scss'
})

export class CompanyRegistration {

  companyForm: FormGroup;

  constructor(private fb: FormBuilder) {

    this.companyForm = this.fb.group({

      // Company Details
      companyName: ['', Validators.required],
      businessType: ['', Validators.required],
      companyEmail: ['', [Validators.required, Validators.email]],
      contactNumber: ['', [
        Validators.required,
        Validators.pattern(/^[6-9]\d{9}$/)
      ]],

      gstNumber: [''],
      panNumber: [''],

      // Address Details
      address: ['', Validators.required],
      country: ['India', Validators.required],
      state: ['', Validators.required],
      city: ['', Validators.required],
      pinCode: ['', [
        Validators.required,
        Validators.pattern(/^\d{6}$/)
      ]],

      // Admin Details
      adminName: ['', Validators.required],
      adminEmail: ['', [Validators.required, Validators.email]],

      password: ['', [
        Validators.required,
        Validators.minLength(8)
      ]],

      confirmPassword: ['', Validators.required],

      terms: [false, Validators.requiredTrue]

    }, {
      validators: this.passwordMatchValidator
    });

  }

  // Password Match Validation
  passwordMatchValidator(
    control: AbstractControl
  ): ValidationErrors | null {

    const password = control.get('password')?.value;
    const confirmPassword = control.get('confirmPassword')?.value;

    if (password && confirmPassword && password !== confirmPassword) {
      return { passwordMismatch: true };
    }

    return null;
  }

  // Submit Form
  onSubmit(): void {

    if (this.companyForm.invalid) {

      this.companyForm.markAllAsTouched();

      return;
    }

    console.log('Company Registration Data:');

    console.log(this.companyForm.value);

  }

}