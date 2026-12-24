import { HttpErrorResponse } from '@angular/common/http';

/** The envelope every backend endpoint returns. */
export interface ApiResponse<T> {
  success: boolean;
  message: string;
  data: T | null;
  errors: string[] | null;
  statusCode: number;
}

/** data of POST /auth/login */
export interface LoginResponse {
  token: string;
  expiresAt: string;
  userId: string;
  fullName: string;
  email: string;
  tenantId: number | null;
  tenantName: string | null;
  branchId: number | null;
  roles: string[];
}

/** Body of POST /auth/register-company */
export interface RegisterCompanyRequest {
  companyName: string;
  businessType: string | null;
  companyEmail: string | null;
  mobile: string | null;
  gstNumber: string | null;
  panNumber: string | null;
  address: string | null;
  country: string | null;
  state: string | null;
  city: string | null;
  pincode: string | null;
  adminFullName: string;
  email: string;
  password: string;
}

/** data of POST /auth/register-company */
export interface RegisterCompanyResponse {
  tenantId: number;
  companyName: string;
  companyCode: string;
  adminUserId: string;
  adminEmail: string;
}

/** A failed API call reduced to what a screen can show. */
export interface ApiFailure {
  status: number;
  message: string;
  errors: string[];
}

export function toApiFailure(error: unknown): ApiFailure {
  if (error instanceof HttpErrorResponse) {
    if (error.status === 0) {
      return {
        status: 0,
        message: 'Cannot reach the server. Check that the API is running and try again.',
        errors: []
      };
    }
    const body = error.error as Partial<ApiResponse<unknown>> | null;
    if (body && typeof body === 'object' && typeof body.message === 'string') {
      return { status: error.status, message: body.message, errors: body.errors ?? [] };
    }
    return { status: error.status, message: `Request failed (${error.status}).`, errors: [] };
  }
  return { status: -1, message: 'Something went wrong. Please try again.', errors: [] };
}
