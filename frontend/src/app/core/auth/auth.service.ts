import { HttpClient } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { map, Observable, tap } from 'rxjs';
import { LoginRequest, LoginResponse, RegisterRequest, UserResponse } from '../models/api.models';

/**
 * Key under which the session is kept. sessionStorage is cleared when the tab closes.
 * Trade-off (documented in the README): it is readable by JavaScript, so an XSS bug could steal the token;
 * an httpOnly cookie would avoid that at the cost of CSRF protection.
 */
export const SESSION_STORAGE_KEY = 'expense-tracker.session';

/** Holds the logged-in session as signals, so templates and guards react to login/logout. */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly session = signal<LoginResponse | null>(readStoredSession());

  readonly user = computed(() => this.session()?.user ?? null);
  readonly token = computed(() => this.session()?.accessToken ?? null);

  /** Expiry is checked when the session is restored; a token that expires later is caught by a 401. */
  readonly isAuthenticated = computed(() => this.session() !== null);

  login(request: LoginRequest): Observable<UserResponse> {
    return this.http.post<LoginResponse>('/api/auth/login', request).pipe(
      tap((session) => this.startSession(session)),
      map((session) => session.user),
    );
  }

  register(request: RegisterRequest): Observable<UserResponse> {
    return this.http.post<UserResponse>('/api/users', request);
  }

  logout(): void {
    sessionStorage.removeItem(SESSION_STORAGE_KEY);
    this.session.set(null);
  }

  private startSession(session: LoginResponse): void {
    sessionStorage.setItem(SESSION_STORAGE_KEY, JSON.stringify(session));
    this.session.set(session);
  }
}

function readStoredSession(): LoginResponse | null {
  const stored = sessionStorage.getItem(SESSION_STORAGE_KEY);
  if (!stored) {
    return null;
  }

  try {
    const session = JSON.parse(stored) as LoginResponse;
    if (session.accessToken && Date.parse(session.expiresAt) > Date.now()) {
      return session;
    }
  } catch {
    // Corrupted value: treat it as no session.
  }

  sessionStorage.removeItem(SESSION_STORAGE_KEY);
  return null;
}
