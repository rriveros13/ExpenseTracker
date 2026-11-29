import { signal } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { AuthService } from '../auth/auth.service';
import { Shell } from './shell';

describe('Shell', () => {
  const logout = vi.fn();
  const user = signal({ id: 'user-1', email: 'ana@example.com', displayName: 'Ana Demo', createdAt: '' });

  const setup = async () => {
    logout.mockReset();
    TestBed.configureTestingModule({
      imports: [Shell],
      providers: [provideRouter([]), { provide: AuthService, useValue: { user, logout } }],
    });

    const fixture = TestBed.createComponent(Shell);
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    await fixture.whenStable();

    return { fixture, navigate, element: fixture.nativeElement as HTMLElement };
  };

  it("shows the logged-in user's name in the top bar", async () => {
    const { element } = await setup();

    expect(element.querySelector('.user-name')?.textContent).toContain('Ana Demo');
  });

  it('logs out and goes to the login page', async () => {
    const { element, navigate } = await setup();

    element.querySelector<HTMLButtonElement>('button[aria-label="Log out"]')!.click();

    expect(logout).toHaveBeenCalledOnce();
    expect(navigate).toHaveBeenCalledWith('/login');
  });
});
