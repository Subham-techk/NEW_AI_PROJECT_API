import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { API_BASE_URL } from '../config/api.config';
import { AuthService } from '../services/auth.service';

/**
 * Sends the signed-in user's token with every call to our API, and signs the
 * user out when the API says the token is no longer valid.
 */
export const authInterceptor: HttpInterceptorFn = (request, next) => {
  if (!request.url.startsWith(API_BASE_URL)) {
    return next(request);
  }

  const auth = inject(AuthService);
  const token = auth.token();
  const isAuthCall = request.url.startsWith(`${API_BASE_URL}/auth/`);

  const outgoing =
    token && !isAuthCall ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : request;

  return next(outgoing).pipe(
    catchError((error: unknown) => {
      // A 401 on login just means wrong credentials; anywhere else the session has ended.
      if (error instanceof HttpErrorResponse && error.status === 401 && !isAuthCall && auth.isAuthenticated()) {
        auth.logout();
      }
      return throwError(() => error);
    })
  );
};
