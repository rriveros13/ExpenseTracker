import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { of, throwError } from 'rxjs';
import { AuthService } from '../../core/auth/auth.service';
import { RegisterPage } from './register.page';

describe('RegisterPage', () => {
  const register = vi.fn();
  const login = vi.fn();
  const user = { id: 'user-1', email: 'ana@example.com', displayName: 'Ana', createdAt: '2026-11-29T12:00:00Z' };

  const setup = async () => {
    register.mockReset();
    login.mockReset();
    TestBed.configureTestingModule({
      imports: [RegisterPage],
      providers: [provideRouter([]), { provide: AuthService, useValue: { register, login } }],
    });

    const fixture = TestBed.createComponent(RegisterPage);
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    await fixture.whenStable();

    return { fixture, navigate, element: fixture.nativeElement as HTMLElement };
  };

  const type = (element: HTMLElement, control: string, value: string) => {
    const input = element.querySelector<HTMLInputElement>(`input[formcontrolname="${control}"]`)!;
    input.value = value;
    input.dispatchEvent(new Event('input'));
  };

  const fillAndSubmit = async (fixture: ComponentFixture<RegisterPage>, element: HTMLElement) => {
    type(element, 'displayName', 'Ana');
    type(element, 'email', 'ana@example.com');
    type(element, 'password', 'S3cure-pass');
    element.querySelector('form')!.dispatchEvent(new Event('submit'));
    await fixture.whenStable();
  };

  const problem = (status: number, body: object) => new HttpErrorResponse({ status, error: { status, ...body } });

  it('creates the account, logs in with the same credentials and opens the expenses page', async () => {
    const { fixture, element, navigate } = await setup();
    register.mockReturnValue(of(user));
    login.mockReturnValue(of(user));

    await fillAndSubmit(fixture, element);

    expect(register).toHaveBeenCalledWith({ displayName: 'Ana', email: 'ana@example.com', password: 'S3cure-pass' });
    expect(login).toHaveBeenCalledWith({ email: 'ana@example.com', password: 'S3cure-pass' });
    expect(navigate).toHaveBeenCalledWith('/expenses');
  });

  it('shows on the email field that the email is already registered', async () => {
    const { fixture, element, navigate } = await setup();
    register.mockReturnValue(
      throwError(() => problem(409, { detail: 'Email is already registered.', code: 'users.email.already_in_use' })),
    );

    await fillAndSubmit(fixture, element);

    expect(element.querySelector('mat-error')?.textContent).toContain('Email is already registered.');
    expect(login).not.toHaveBeenCalled();
    expect(navigate).not.toHaveBeenCalled();
  });

  it('shows the API validation errors next to their fields', async () => {
    const { fixture, element } = await setup();
    register.mockReturnValue(throwError(() => problem(400, { errors: { displayName: ['Display name is required.'] } })));

    await fillAndSubmit(fixture, element);

    expect(element.querySelector('mat-error')?.textContent).toContain('Display name is required.');
  });
});
