import { PLATFORM_ID, Service, inject } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Observable, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  ForgotPasswordRequest,
  LoginRequest,
  LoginResponse,
  PasswordResetResponse,
  RegisterRequest,
  RegisterResponse,
  ResetPasswordRequest,
  UserRole,
} from '../models/auth.models';

@Service()
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly isBrowser = isPlatformBrowser(inject(PLATFORM_ID));

  login(body: LoginRequest): Observable<LoginResponse> {
    return this.http
      .post<LoginResponse>(`${environment.apiUrl}/auth/login`, body)
      .pipe(tap((res) => this.saveSession(res))); // tap allows us to save the token.
  }

  register(body: RegisterRequest): Observable<RegisterResponse> {
    return this.http.post<RegisterResponse>(`${environment.apiUrl}/auth/register`, body);
  }

  forgotPassword(body: ForgotPasswordRequest): Observable<PasswordResetResponse> {
    return this.http.post<PasswordResetResponse>(`${environment.apiUrl}/auth/forgot-password`, body);
  }

  resetPassword(body: ResetPasswordRequest): Observable<PasswordResetResponse> {
    return this.http.post<PasswordResetResponse>(`${environment.apiUrl}/auth/reset-password`, body);
  }

  // the token info is part of every http request.
  getToken(): string | null {
    if (!this.isBrowser) return null;

    const expiresAt = localStorage.getItem('expiresAt');
    if (expiresAt && new Date(expiresAt) <= new Date()) {
      this.logout();
    }
    return localStorage.getItem('token');
  }
  getRole(): UserRole | null {
    if (!this.isBrowser) return null;
    return localStorage.getItem('role') as UserRole | null;
  }
  // id of the logged in user, read from the token (the "nameid" claim)
  getUserId(): number | null {
    const token = this.getToken();
    if (!token) return null;
    try {
      const payload = JSON.parse(atob(token.split('.')[1].replace(/-/g, '+').replace(/_/g, '/')));
      const id = payload.nameid ?? payload['http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier'];
      return id ? Number(id) : null;
    } catch {
      return null;
    }
  }

  logout(): void {
    if (!this.isBrowser) return;
    localStorage.removeItem('token');
    localStorage.removeItem('expiresAt');
    localStorage.removeItem('role');
  }
  private saveSession(res: LoginResponse): void {
    if (!this.isBrowser) return;
    localStorage.setItem('token', res.token);
    localStorage.setItem('expiresAt', res.expiresAt);
    localStorage.setItem('role', res.role);
  }
}
