import { ChangeDetectionStrategy, Component } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { RouterLink } from '@angular/router';

@Component({
  selector: 'app-not-found-page',
  imports: [RouterLink, MatButtonModule],
  template: `
    <h1>Page not found</h1>
    <p>The page you are looking for does not exist.</p>
    <a mat-flat-button routerLink="/expenses">Go to my expenses</a>
  `,
  styles: `
    :host {
      display: block;
      padding: 48px 16px;
      text-align: center;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NotFoundPage {}
