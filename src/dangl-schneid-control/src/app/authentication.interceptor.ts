import {
  HttpErrorResponse,
  HttpInterceptorFn,
  HttpRequest,
} from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';
import { AuthenticationStateService } from './services/authentication-state.service';

const SAFE_METHODS = new Set(['GET', 'HEAD', 'OPTIONS']);

export const authenticationInterceptor: HttpInterceptorFn = (request, next) => {
  const state = inject(AuthenticationStateService);
  const securedRequest = addAntiforgeryToken(request, state.antiforgeryToken);

  return next(securedRequest).pipe(
    catchError((error: unknown) => {
      if (
        error instanceof HttpErrorResponse
        && (error.status === 401 || error.status === 403)
      ) {
        state.markUnauthorized();
      }

      return throwError(() => error);
    })
  );
};

function addAntiforgeryToken(
  request: HttpRequest<unknown>,
  token?: string
): HttpRequest<unknown> {
  if (!token || SAFE_METHODS.has(request.method.toUpperCase()) || !request.url.startsWith('/')) {
    return request;
  }

  return request.clone({
    setHeaders: {
      'X-CSRF-TOKEN': token,
    },
  });
}
