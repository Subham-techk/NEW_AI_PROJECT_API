import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { routes } from '../../app.routes';
import { API_BASE_URL } from '../config/api.config';
import { authInterceptor } from '../interceptors/auth.interceptor';
import { toApiFailure } from '../models/api.models';
import { LOGIN_URL, loginReply, signInAs } from '../testing/auth-test-helpers';
import { AUTH_STORAGE_KEY, AuthService, toUserRole } from './auth.service';
import { HttpClient } from '@angular/common/http';

describe('AuthService', () => {
  let auth: AuthService;
  let http: HttpTestingController;

  function setup(): void {
    TestBed.configureTestingModule({
      providers: [
        provideRouter(routes),
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting()
      ]
    });
    auth = TestBed.inject(AuthService);
    http = TestBed.inject(HttpTestingController);
  }

  beforeEach(() => localStorage.clear());
  afterEach(() => {
    http.verify();
    auth.logout();
  });

  it('should start unauthenticated when localStorage is empty', () => {
    setup();
    expect(auth.isAuthenticated()).toBeFalse();
    expect(auth.role()).toBeNull();
    expect(auth.token()).toBeNull();
  });

  it('should sign in through the API and keep the company from the response', () => {
    setup();
    let signedIn = '';
    auth.login('  asha@acme.test ', 'Passw0rd1').subscribe((user) => (signedIn = user.fullName));

    const call = http.expectOne(LOGIN_URL);
    expect(call.request.method).toBe('POST');
    expect(call.request.body).toEqual({ email: 'asha@acme.test', password: 'Passw0rd1' });
    call.flush(loginReply('Admin'));

    expect(signedIn).toBe('Asha Verma');
    expect(auth.isAuthenticated()).toBeTrue();
    expect(auth.role()).toBe('Admin');
    expect(auth.token()).toBe('test-token');
    expect(auth.currentUser()?.tenantId).toBe(7);
    expect(auth.currentUser()?.tenantName).toBe('Acme Transport');
    expect(auth.currentUser()?.avatarInitials).toBe('AV');
    expect(localStorage.getItem(AUTH_STORAGE_KEY)).toContain('test-token');
  });

  it('should stay signed out and report the API message when the password is wrong', () => {
    setup();
    let message = '';
    auth.login('asha@acme.test', 'wrong').subscribe({ error: (e) => (message = toApiFailure(e).message) });

    http.expectOne(LOGIN_URL).flush(
      { success: false, message: 'Invalid email or password.', data: null, errors: null, statusCode: 401 },
      { status: 401, statusText: 'Unauthorized' }
    );

    expect(message).toBe('Invalid email or password.');
    expect(auth.isAuthenticated()).toBeFalse();
  });

  it('should explain when the server cannot be reached', () => {
    setup();
    let message = '';
    auth.login('asha@acme.test', 'Passw0rd1').subscribe({ error: (e) => (message = toApiFailure(e).message) });
    http.expectOne(LOGIN_URL).error(new ProgressEvent('error'), { status: 0 });
    expect(message).toContain('Cannot reach the server');
  });

  it('should restore a saved session and discard an expired one', () => {
    setup();
    signInAs(auth, http, 'Dispatcher');
    const saved = localStorage.getItem(AUTH_STORAGE_KEY)!;

    TestBed.resetTestingModule();
    setup();
    expect(auth.isAuthenticated()).toBeTrue();
    expect(auth.role()).toBe('Dispatcher');

    const expired = { ...JSON.parse(saved), expiresAt: new Date(Date.now() - 1000).toISOString() };
    localStorage.setItem(AUTH_STORAGE_KEY, JSON.stringify(expired));
    TestBed.resetTestingModule();
    setup();
    expect(auth.isAuthenticated()).toBeFalse();
    expect(localStorage.getItem(AUTH_STORAGE_KEY)).toBeNull();
  });

  it('should send the token to the API but not to login or other sites, and sign out on 401', () => {
    setup();
    signInAs(auth, http, 'Admin');
    const client = TestBed.inject(HttpClient);

    client.get(`${API_BASE_URL}/branches`).subscribe();
    client.get('https://example.test/data').subscribe();
    auth.login('asha@acme.test', 'Passw0rd1').subscribe();

    expect(http.expectOne(`${API_BASE_URL}/branches`).request.headers.get('Authorization')).toBe('Bearer test-token');
    expect(http.expectOne('https://example.test/data').request.headers.has('Authorization')).toBeFalse();
    expect(http.expectOne(LOGIN_URL).request.headers.has('Authorization')).toBeFalse();

    client.get(`${API_BASE_URL}/users/me`).subscribe({ error: () => undefined });
    http.expectOne(`${API_BASE_URL}/users/me`).flush(null, { status: 401, statusText: 'Unauthorized' });
    expect(auth.isAuthenticated()).toBeFalse();
  });

  it('should map API roles onto app roles', () => {
    expect(toUserRole(['TenantAdmin'])).toBe('Admin');
    expect(toUserRole(['Accountant'])).toBe('Accountant');
    expect(toUserRole(['User'])).toBe('Driver');
    expect(toUserRole([])).toBe('Driver');
  });

  it('should enforce role-based route permissions accurately', () => {
    setup();
    signInAs(auth, http, 'Admin');
    expect(auth.canAccessRoute('/settings')).toBeTrue();
    expect(auth.canAccessRoute('/finance/invoices')).toBeTrue();

    signInAs(auth, http, 'Dispatcher');
    expect(auth.canAccessRoute('/trips')).toBeTrue();
    expect(auth.canAccessRoute('/settings')).toBeFalse();
    expect(auth.canAccessRoute('/finance/invoices')).toBeFalse();

    signInAs(auth, http, 'Accountant');
    expect(auth.canAccessRoute('/finance/invoices')).toBeTrue();
    expect(auth.canAccessRoute('/drivers')).toBeFalse();

    signInAs(auth, http, 'Driver');
    expect(auth.canAccessRoute('/trips')).toBeTrue();
    expect(auth.canAccessRoute('/vehicles')).toBeTrue();
    expect(auth.canAccessRoute('/finance/ledger')).toBeFalse();
  });
});
