import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { of, throwError } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { LoginPage, safeReturnUrl } from './login.page';

describe('LoginPage', () => {
  const login = vi.fn();
  const user = { id: 'user-1', email: 'ana@example.com', displayName: 'Ana', createdAt: '2026-11-29T12:00:00Z' };

  const setup = async (returnUrl?: string) => {
    login.mockReset();
    TestBed.configureTestingModule({
      imports: [LoginPage],
      providers: [provideRouter([]), { provide: AuthService, useValue: { login } }],
    });

    const fixture = TestBed.createComponent(LoginPage);
    if (returnUrl) {
      fixture.componentRef.setInput('returnUrl', returnUrl);
    }
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    await fixture.whenStable();

    return { fixture, navigate, element: fixture.nativeElement as HTMLElement };
  };

  const type = (element: HTMLElement, selector: string, value: string) => {
    const input = element.querySelector<HTMLInputElement>(selector)!;
    input.value = value;
    input.dispatchEvent(new Event('input'));
  };

  const submit = async (fixture: ComponentFixture<LoginPage>, element: HTMLElement) => {
    element.querySelector('form')!.dispatchEvent(new Event('submit'));
    await fixture.whenStable();
  };

  const fillValidCredentials = (element: HTMLElement) => {
    type(element, 'input[formcontrolname="email"]', 'ana@example.com');
    type(element, 'input[formcontrolname="password"]', 'S3cure-pass');
  };

  it('shows what is missing and does not call the API when the form is empty', async () => {
    const { fixture, element } = await setup();

    await submit(fixture, element);

    expect(element.textContent).toContain('Email is required.');
    expect(element.textContent).toContain('Password is required.');
    expect(login).not.toHaveBeenCalled();
  });

  it('logs in with the typed credentials and opens the expenses page', async () => {
    const { fixture, element, navigate } = await setup();
    login.mockReturnValue(of(user));

    fillValidCredentials(element);
    await submit(fixture, element);

    expect(login).toHaveBeenCalledWith({ email: 'ana@example.com', password: 'S3cure-pass' });
    expect(navigate).toHaveBeenCalledWith('/expenses');
  });

  it('goes back to the page the user was trying to open', async () => {
    const { fixture, element, navigate } = await setup('/expenses?month=2026-11');
    login.mockReturnValue(of(user));

    fillValidCredentials(element);
    await submit(fixture, element);

    expect(navigate).toHaveBeenCalledWith('/expenses?month=2026-11');
  });

  it('shows a clear message when the credentials are wrong', async () => {
    const { fixture, element, navigate } = await setup();
    login.mockReturnValue(throwError(() => new HttpErrorResponse({ status: 401 })));

    fillValidCredentials(element);
    await submit(fixture, element);

    expect(element.querySelector('[role="alert"]')?.textContent).toContain('Invalid email or password.');
    expect(navigate).not.toHaveBeenCalled();
  });

  describe('safeReturnUrl', () => {
    it('keeps in-app paths', () => {
      expect(safeReturnUrl('/expenses?month=2026-11')).toBe('/expenses?month=2026-11');
    });

    it('ignores missing values and links to other sites', () => {
      expect(safeReturnUrl(undefined)).toBe('/expenses');
      expect(safeReturnUrl('https://evil.example')).toBe('/expenses');
      expect(safeReturnUrl('//evil.example')).toBe('/expenses');
    });
  });
});
