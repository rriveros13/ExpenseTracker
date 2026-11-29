import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { authInterceptor } from './auth.interceptor';
import { AuthService } from './auth.service';

describe('authInterceptor', () => {
  const token = signal<string | null>(null);
  const logout = vi.fn(() => token.set(null));

  beforeEach(() => {
    token.set(null);
    logout.mockClear();

    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
        provideRouter([]),
        { provide: AuthService, useValue: { token, logout } },
      ],
    });
  });

  afterEach(() => TestBed.inject(HttpTestingController).verify());

  const http = () => TestBed.inject(HttpClient);
  const backend = () => TestBed.inject(HttpTestingController);

  it('adds the bearer token to API requests when logged in', () => {
    token.set('token-123');

    http().get('/api/expenses').subscribe();

    expect(backend().expectOne('/api/expenses').request.headers.get('Authorization')).toBe('Bearer token-123');
  });

  it('sends API requests without a token when logged out', () => {
    http().get('/api/categories').subscribe();

    expect(backend().expectOne('/api/categories').request.headers.has('Authorization')).toBe(false);
  });

  it('never sends the token to other hosts', () => {
    token.set('token-123');

    http().get('https://fonts.googleapis.com/css2').subscribe();

    expect(backend().expectOne('https://fonts.googleapis.com/css2').request.headers.has('Authorization')).toBe(false);
  });

  it('logs out and goes to the login page when an authenticated request gets 401', () => {
    token.set('expired-token');
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    http().get('/api/expenses').subscribe({ error: () => undefined });
    backend().expectOne('/api/expenses').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(logout).toHaveBeenCalledOnce();
    expect(navigate).toHaveBeenCalledWith(['/login']);
  });

  it('lets the login page handle its own 401 (wrong credentials)', () => {
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);

    http().post('/api/auth/login', {}).subscribe({ error: () => undefined });
    backend().expectOne('/api/auth/login').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(logout).not.toHaveBeenCalled();
    expect(navigate).not.toHaveBeenCalled();
  });
});
