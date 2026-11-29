import { ChangeDetectionStrategy, Component } from '@angular/core';

// Temporary page so the logged-in area can be reached; replaced by the expense list in the next step.
@Component({
  selector: 'app-expenses-page',
  template: `<h1>My expenses</h1>`,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ExpensesPage {}
