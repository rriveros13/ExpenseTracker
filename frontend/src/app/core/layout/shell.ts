import { ChangeDetectionStrategy, Component, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatToolbarModule } from '@angular/material/toolbar';
import { Router, RouterLink, RouterOutlet } from '@angular/router';
import { AuthService } from '../auth/auth.service';

/** Layout for the logged-in area: top bar with the user's name and a logout button. */
@Component({
  selector: 'app-shell',
  imports: [RouterOutlet, RouterLink, MatToolbarModule, MatButtonModule, MatIconModule],
  template: `
    <mat-toolbar class="toolbar">
      <a class="brand" routerLink="/expenses">Expense Tracker</a>
      <span class="spacer"></span>
      @if (user(); as user) {
        <span class="user-name">{{ user.displayName }}</span>
      }
      <button mat-icon-button type="button" (click)="logout()" aria-label="Log out" title="Log out">
        <mat-icon>logout</mat-icon>
      </button>
    </mat-toolbar>

    <main class="content">
      <router-outlet />
    </main>
  `,
  styles: `
    .toolbar {
      position: sticky;
      top: 0;
      z-index: 1;
      gap: 8px;
    }

    .brand {
      color: inherit;
      text-decoration: none;
      font: var(--mat-sys-title-large);
    }

    .spacer {
      flex: 1;
    }

    .user-name {
      font: var(--mat-sys-body-large);
    }

    .content {
      max-width: 1040px;
      margin: 0 auto;
      padding: 16px;
    }

    @media (max-width: 599px) {
      .user-name {
        display: none;
      }
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class Shell {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly user = this.auth.user;

  protected logout(): void {
    this.auth.logout();
    void this.router.navigateByUrl('/login');
  }
}
