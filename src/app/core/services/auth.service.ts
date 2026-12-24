import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, map, tap } from 'rxjs';
import { API_BASE_URL } from '../config/api.config';
import {
  ApiResponse,
  LoginResponse,
  RegisterCompanyRequest,
  RegisterCompanyResponse
} from '../models/api.models';
import { AuthUser, UserRole } from '../models/tms.models';

const ROUTE_ROLE_MATRIX: Record<string, UserRole[]> = {
  '/dashboard': ['Admin', 'Dispatcher', 'Accountant', 'Driver'],
  '/trips': ['Admin', 'Dispatcher', 'Driver'],
  '/routes': ['Admin', 'Dispatcher'],
  '/fleet': ['Admin', 'Dispatcher'],
  '/vehicles': ['Admin', 'Dispatcher', 'Driver'],
  '/drivers': ['Admin', 'Dispatcher'],
  '/fuel-maintenance': ['Admin', 'Dispatcher', 'Driver'],
  '/parties': ['Admin', 'Dispatcher', 'Accountant'],
  '/parties/customers': ['Admin', 'Dispatcher', 'Accountant'],
  '/parties/vendors': ['Admin', 'Accountant'],
  '/finance/ledger': ['Admin', 'Accountant'],
  '/finance/invoices': ['Admin', 'Accountant'],
  '/reports': ['Admin', 'Accountant'],
  '/settings': ['Admin']
};

const ROLE_TITLES: Record<UserRole, string> = {
  Admin: 'Company Administrator',
  Dispatcher: 'Dispatcher',
  Accountant: 'Accountant',
  Driver: 'Driver'
};

export const AUTH_STORAGE_KEY = 'meridian_tms_auth_session_v2';

/** What is kept in the browser between page loads. */
interface AuthSession {
  token: string;
  /** ISO time after which the API rejects the token. */
  expiresAt: string;
  user: AuthUser;
}

/** Longest delay setTimeout can hold (about 24 days). */
const MAX_TIMER_MS = 2_147_483_647;

/**
 * Maps the API's roles onto the roles this app's menus understand.
 * A company's TenantAdmin is the app's Admin; any role the app does not know
 * gets the most limited view.
 */
export function toUserRole(apiRoles: readonly string[]): UserRole {
  if (apiRoles.includes('TenantAdmin')) return 'Admin';
  const known: UserRole[] = ['Admin', 'Dispatcher', 'Accountant', 'Driver'];
  return known.find((r) => apiRoles.includes(r)) ?? 'Driver';
}

function initialsOf(fullName: string): string {
  const letters = fullName
    .split(/\s+/)
    .filter(Boolean)
    .slice(0, 2)
    .map((word) => word.charAt(0).toUpperCase())
    .join('');
  return letters || 'U';
}

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);

  private readonly session = signal<AuthSession | null>(this.loadStoredSession());
  private expiryTimer: ReturnType<typeof setTimeout> | undefined;

  readonly currentUser = computed<AuthUser | null>(() => this.session()?.user ?? null);
  readonly isAuthenticated = computed(() => !!this.session());
  readonly role = computed<UserRole | null>(() => this.session()?.user.role ?? null);
  /** Bearer token for API calls, or null when signed out. */
  readonly token = computed<string | null>(() => this.session()?.token ?? null);

  constructor() {
    this.scheduleExpiry(this.session());
  }

  /** Signs in against the API. Errors reach the caller as HttpErrorResponse. */
  login(email: string, password: string): Observable<AuthUser> {
    return this.http
      .post<ApiResponse<LoginResponse>>(`${API_BASE_URL}/auth/login`, { email: email.trim(), password })
      .pipe(
        map((response) => {
          if (!response.data) {
            throw new Error('Login response had no data.');
          }
          return this.toSession(response.data);
        }),
        tap((session) => this.startSession(session)),
        map((session) => session.user)
      );
  }

  /** Creates a company and its first administrator. Does not sign in. */
  registerCompany(request: RegisterCompanyRequest): Observable<RegisterCompanyResponse> {
    return this.http
      .post<ApiResponse<RegisterCompanyResponse>>(`${API_BASE_URL}/auth/register-company`, request)
      .pipe(
        map((response) => {
          if (!response.data) {
            throw new Error('Registration response had no data.');
          }
          return response.data;
        })
      );
  }

  logout(): void {
    this.clearSession();
    this.router.navigateByUrl('/login');
  }

  canAccessRoute(route: string, roleOverride?: UserRole | null): boolean {
    const activeRole = roleOverride ?? this.role();
    if (!activeRole) return false;
    const allowed = ROUTE_ROLE_MATRIX[route];
    return allowed ? allowed.includes(activeRole) : true;
  }

  private toSession(data: LoginResponse): AuthSession {
    const role = toUserRole(data.roles ?? []);
    return {
      token: data.token,
      expiresAt: data.expiresAt,
      user: {
        id: data.userId,
        fullName: data.fullName,
        email: data.email,
        role,
        title: ROLE_TITLES[role],
        avatarInitials: initialsOf(data.fullName),
        tenantId: data.tenantId,
        tenantName: data.tenantName,
        branchId: data.branchId
      }
    };
  }

  private startSession(session: AuthSession): void {
    this.session.set(session);
    try {
      localStorage.setItem(AUTH_STORAGE_KEY, JSON.stringify(session));
    } catch {
      // Storage unavailable: the session still works until the tab closes.
    }
    this.scheduleExpiry(session);
  }

  private clearSession(): void {
    clearTimeout(this.expiryTimer);
    this.session.set(null);
    try {
      localStorage.removeItem(AUTH_STORAGE_KEY);
    } catch {
      // Ignore storage errors
    }
  }

  /** Signs the user out at the moment the token stops being accepted. */
  private scheduleExpiry(session: AuthSession | null): void {
    clearTimeout(this.expiryTimer);
    if (!session) return;
    const remainingMs = Date.parse(session.expiresAt) - Date.now();
    this.expiryTimer = setTimeout(() => this.logout(), Math.min(Math.max(remainingMs, 0), MAX_TIMER_MS));
  }

  private loadStoredSession(): AuthSession | null {
    try {
      const raw = localStorage.getItem(AUTH_STORAGE_KEY);
      if (!raw) return null;
      const parsed = JSON.parse(raw) as AuthSession;
      const expiresAt = Date.parse(parsed?.expiresAt);
      if (parsed?.token && parsed.user?.email && parsed.user.role && expiresAt > Date.now()) {
        return parsed;
      }
      localStorage.removeItem(AUTH_STORAGE_KEY);
    } catch {
      // Ignore malformed storage
    }
    return null;
  }
}
