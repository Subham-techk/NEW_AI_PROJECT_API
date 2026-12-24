import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { toApiFailure } from '../../core/models/api.models';
import { AuthService } from '../../core/services/auth.service';
import { HOME_ROUTE } from '../../core/services/navigation.config';
import { ToastService } from '../../core/services/toast.service';
import { AppIconComponent, IconName } from '../../shared/components/app-icon/app-icon.component';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink, AppIconComponent],
  templateUrl: './login.component.html',
  styleUrl: './login.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class LoginComponent {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly toast = inject(ToastService);

  /** Email of a company admin who has just registered and was sent here to sign in. */
  protected readonly registeredEmail = this.route.snapshot.queryParamMap.get('registered');

  protected readonly showPassword = signal<boolean>(false);
  protected readonly authError = signal<string | null>(null);
  protected readonly submitting = signal<boolean>(false);

  protected readonly highlights: { icon: IconName; title: string; text: string }[] = [
    { icon: 'route', title: 'Dispatch in minutes', text: 'Book a load, assign a vehicle and driver, and follow it to delivery.' },
    { icon: 'shield', title: 'Never miss a renewal', text: 'Insurance, permit and licence dates are watched for you.' },
    { icon: 'wallet', title: 'Billing that adds up', text: 'Invoices, payments and trip costs sit in one ledger.' }
  ];

  protected readonly form = this.fb.nonNullable.group({
    email: [this.registeredEmail ?? '', [Validators.required, Validators.email]],
    password: ['', [Validators.required]]
  });

  protected submitLogin(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    if (this.submitting()) {
      return;
    }

    const { email, password } = this.form.getRawValue();
    this.authError.set(null);
    this.submitting.set(true);

    this.auth.login(email, password).subscribe({
      next: (user) => {
        this.submitting.set(false);
        const company = user.tenantName ? ` · ${user.tenantName}` : '';
        this.toast.success(`Welcome, ${user.fullName}`, `Signed in as ${user.role}${company}.`);
        this.router.navigateByUrl(HOME_ROUTE);
      },
      error: (error: unknown) => {
        this.submitting.set(false);
        this.authError.set(toApiFailure(error).message);
      }
    });
  }
}
