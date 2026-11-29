import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { LoginResponse } from '../models/api.models';
import { AuthService, SESSION_STORAGE_KEY } from './auth.service';

describe('AuthService', () => {
  const inOneHour = () => new Date(Date.now() + 60 * 60 * 1000).toISOString();

  const loginResponse = (expiresAt = inOneHour()): LoginResponse => ({
    accessToken: 'token-123',
    expiresAt,
    user: { id: 'user-1', email: 'ana@example.com', displayName: 'Ana', createdAt: '2026-11-29T12:00:00Z' },
  });

  const createService = () => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    return { service: TestBed.inject(AuthService), http: TestBed.inject(HttpTestingController) };
  };

  beforeEach(() => sessionStorage.clear());
  afterEach(() => TestBed.inject(HttpTestingController).verify());

  it('starts logged out when nothing is stored', () => {
    const { service } = createService();

    expect(service.isAuthenticated()).toBe(false);
    expect(service.user()).toBeNull();
    expect(service.token()).toBeNull();
  });

  it('logs in with the API and exposes the user and token', () => {
    const { service, http } = createService();
    let loggedInUser: unknown;

    service.login({ email: 'ana@example.com', password: 'S3cure-pass' }).subscribe((user) => (loggedInUser = user));
    const request = http.expectOne('/api/auth/login');
    request.flush(loginResponse());

    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ email: 'ana@example.com', password: 'S3cure-pass' });
    expect(service.isAuthenticated()).toBe(true);
    expect(service.token()).toBe('token-123');
    expect(service.user()?.displayName).toBe('Ana');
    expect(loggedInUser).toEqual(loginResponse().user);
  });

  it('keeps the session in sessionStorage so a page reload stays logged in', () => {
    sessionStorage.setItem(SESSION_STORAGE_KEY, JSON.stringify(loginResponse()));

    const { service } = createService();

    expect(service.isAuthenticated()).toBe(true);
    expect(service.user()?.email).toBe('ana@example.com');
  });

  it('discards a stored session that has already expired', () => {
    const expired = new Date(Date.now() - 1000).toISOString();
    sessionStorage.setItem(SESSION_STORAGE_KEY, JSON.stringify(loginResponse(expired)));

    const { service } = createService();

    expect(service.isAuthenticated()).toBe(false);
    expect(sessionStorage.getItem(SESSION_STORAGE_KEY)).toBeNull();
  });

  it('ignores a stored session that is not valid JSON', () => {
    sessionStorage.setItem(SESSION_STORAGE_KEY, '{not json');

    const { service } = createService();

    expect(service.isAuthenticated()).toBe(false);
  });

  it('stays logged out when the API rejects the credentials', () => {
    const { service, http } = createService();
    let failed = false;

    service.login({ email: 'ana@example.com', password: 'wrong' }).subscribe({ error: () => (failed = true) });
    http.expectOne('/api/auth/login').flush({ code: 'auth.invalid_credentials' }, { status: 401, statusText: 'Unauthorized' });

    expect(failed).toBe(true);
    expect(service.isAuthenticated()).toBe(false);
    expect(sessionStorage.getItem(SESSION_STORAGE_KEY)).toBeNull();
  });

  it('logs out by clearing the user, the token and the stored session', () => {
    sessionStorage.setItem(SESSION_STORAGE_KEY, JSON.stringify(loginResponse()));
    const { service } = createService();

    service.logout();

    expect(service.isAuthenticated()).toBe(false);
    expect(service.token()).toBeNull();
    expect(sessionStorage.getItem(SESSION_STORAGE_KEY)).toBeNull();
  });

  it('registers through the API without logging in', () => {
    const { service, http } = createService();

    service.register({ email: 'ana@example.com', displayName: 'Ana', password: 'S3cure-pass' }).subscribe();
    const request = http.expectOne('/api/users');
    request.flush(loginResponse().user, { status: 201, statusText: 'Created' });

    expect(request.request.method).toBe('POST');
    expect(service.isAuthenticated()).toBe(false);
  });
});
