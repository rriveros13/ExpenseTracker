import { computed, Injectable, Signal } from '@angular/core';
import { Observable } from 'rxjs';
import { LoginRequest, RegisterRequest, UserResponse } from '../models/api.models';

/** Key under which the session is kept in sessionStorage (cleared when the tab closes). */
export const SESSION_STORAGE_KEY = 'expense-tracker.session';

// Red phase stub: implemented in the next commit.
const notImplemented = (): never => {
  throw new Error('Not implemented');
};

@Injectable({ providedIn: 'root' })
export class AuthService {
  readonly user: Signal<UserResponse | null> = computed(notImplemented);
  readonly token: Signal<string | null> = computed(notImplemented);
  readonly isAuthenticated: Signal<boolean> = computed(notImplemented);

  login(_request: LoginRequest): Observable<UserResponse> {
    return notImplemented();
  }

  register(_request: RegisterRequest): Observable<UserResponse> {
    return notImplemented();
  }

  logout(): void {
    notImplemented();
  }
}
