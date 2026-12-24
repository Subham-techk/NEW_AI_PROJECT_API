import { HttpTestingController } from '@angular/common/http/testing';
import { API_BASE_URL } from '../config/api.config';
import { ApiResponse, LoginResponse } from '../models/api.models';
import { UserRole } from '../models/tms.models';
import { AuthService } from '../services/auth.service';

export const LOGIN_URL = `${API_BASE_URL}/auth/login`;

/** A login reply as the API would send it for a user with the given app role. */
export function loginReply(role: UserRole, overrides: Partial<LoginResponse> = {}): ApiResponse<LoginResponse> {
  return {
    success: true,
    message: 'Login successful.',
    statusCode: 200,
    errors: null,
    data: {
      token: 'test-token',
      expiresAt: new Date(Date.now() + 60 * 60 * 1000).toISOString(),
      userId: 'user-1',
      fullName: 'Asha Verma',
      email: 'asha@acme.test',
      tenantId: 7,
      tenantName: 'Acme Transport',
      branchId: null,
      roles: [role === 'Admin' ? 'TenantAdmin' : role],
      ...overrides
    }
  };
}

/** Signs in through the real AuthService, answering its API call from the test. */
export function signInAs(auth: AuthService, http: HttpTestingController, role: UserRole): void {
  auth.login('asha@acme.test', 'Passw0rd1').subscribe();
  http.expectOne(LOGIN_URL).flush(loginReply(role));
}
