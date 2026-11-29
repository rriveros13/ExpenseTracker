import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ActivatedRouteSnapshot, provideRouter, Router, RouterStateSnapshot, UrlTree } from '@angular/router';
import { authGuard, guestGuard } from './auth.guards';
import { AuthService } from './auth.service';

describe('auth guards', () => {
  const isAuthenticated = signal(false);

  beforeEach(() => {
    isAuthenticated.set(false);
    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: AuthService, useValue: { isAuthenticated } }],
    });
  });

  const run = (guard: typeof authGuard, url = '/expenses') =>
    TestBed.runInInjectionContext(() =>
      guard({} as ActivatedRouteSnapshot, { url } as RouterStateSnapshot),
    );

  const serialize = (result: unknown) => TestBed.inject(Router).serializeUrl(result as UrlTree);

  describe('authGuard', () => {
    it('lets authenticated users in', () => {
      isAuthenticated.set(true);

      expect(run(authGuard)).toBe(true);
    });

    it('sends anonymous users to the login page, remembering where they were going', () => {
      const result = run(authGuard, '/expenses/new');

      expect(result).toBeInstanceOf(UrlTree);
      expect(serialize(result)).toBe('/login?returnUrl=%2Fexpenses%2Fnew');
    });
  });

  describe('guestGuard', () => {
    it('lets anonymous users see the login and register pages', () => {
      expect(run(guestGuard, '/login')).toBe(true);
    });

    it('sends authenticated users straight to their expenses', () => {
      isAuthenticated.set(true);

      expect(serialize(run(guestGuard, '/login'))).toBe('/expenses');
    });
  });
});
