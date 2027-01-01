import { isPlatformBrowser } from '@angular/common';
import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { PLATFORM_ID, inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuthService } from '../services/auth.service';

// adding the token to every request to the API and sends the user to login on 401
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);
  const router = inject(Router);
  const isBrowser = isPlatformBrowser(inject(PLATFORM_ID));

  // Login and registration are public and don't need a token.
  if (
    !req.url.startsWith(environment.apiUrl) ||
    req.url.endsWith('/auth/login') ||
    req.url.endsWith('/auth/register')
  ) {
    return next(req);
  }
  const token = auth.getToken();
  // copy the request and add the token since the request is readonly
  const request = token ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } }) : req;
  return next(request).pipe(
    catchError((err: HttpErrorResponse) => {
      // the server has no token during server side rendering so only redirect in the browser
      if (err.status === 401 && isBrowser) {
        auth.logout(); // delete the token then redirect
        router.navigateByUrl('/login');
      }
      return throwError(() => err);
    }),
  );
};
