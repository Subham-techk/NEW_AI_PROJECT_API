import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { UserRole } from '../../core/models/tms.models';
import { AuthService, DEMO_ACCOUNTS, DemoAccount } from '../../core/services/auth.service';
import { ToastService } from '../../core/services/toast.service';
import { AppIconComponent } from '../../shared/components/app-icon/app-icon.component';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [ReactiveFormsModule, AppIconComponent],
  templateUrl: './login.component.html',
  styleUrl: './login.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class LoginComponent {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);

  protected readonly demoAccounts = DEMO_ACCOUNTS;
  protected readonly selectedRole = signal<UserRole>('Admin');
  protected readonly showPassword = signal<boolean>(false);
  protected readonly authError = signal<string | null>(null);

  protected readonly form = this.fb.nonNullable.group({
    email: ['admin@meridiantms.io', [Validators.required, Validators.email]],
    password: ['password123', [Validators.required, Validators.minLength(6)]]
  });

  protected selectDemoRole(account: DemoAccount): void {
    this.selectedRole.set(account.role);
    this.authError.set(null);
    this.form.patchValue({
      email: account.email,
      password: account.password
    });
  }

  protected quickSignIn(account: DemoAccount): void {
    this.auth.loginAsRole(account.role);
    this.toast.success(`Signed in as ${account.role}`, `Welcome back, ${account.fullName}.`);
    this.router.navigateByUrl('/dashboard');
  }

  protected submitLogin(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }
    const { email, password } = this.form.getRawValue();
    const res = this.auth.login(email, password, this.selectedRole());
    if (!res.ok) {
      this.authError.set(res.error ?? 'Authentication failed.');
      return;
    }
    const user = this.auth.currentUser();
    this.toast.success(
      `Welcome, ${user?.fullName ?? 'User'}`,
      `Loaded ${user?.role} workspace dashboard.`
    );
    this.router.navigateByUrl('/dashboard');
  }
}
