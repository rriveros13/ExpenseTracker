import { DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';
import { MatCardModule } from '@angular/material/card';
import { ExpenseSummary } from '../../core/models/api.models';

/** Monthly totals: overall amount plus one bar per category, sized against the largest category. */
@Component({
  selector: 'app-expense-summary',
  imports: [DecimalPipe, MatCardModule],
  template: `
    <mat-card appearance="outlined" class="summary-card">
      <mat-card-content>
        <p class="caption">Total spent</p>
        <div class="totals">
          <span class="total">{{ summary().total | number: '1.2-2' }}</span>
          <span class="count">{{ summary().count }} {{ summary().count === 1 ? 'expense' : 'expenses' }}</span>
        </div>

        @if (rows().length === 0) {
          <p class="empty">No expenses this month.</p>
        } @else {
          <ul class="categories">
            @for (row of rows(); track row.categoryId) {
              <li>
                <span class="name">{{ row.categoryName }}</span>
                <span class="bar" aria-hidden="true"><span class="fill" [style.width.%]="row.percent"></span></span>
                <span class="amount">{{ row.total | number: '1.2-2' }}</span>
              </li>
            }
          </ul>
        }
      </mat-card-content>
    </mat-card>
  `,
  styles: `
    .summary-card {
      --mat-card-outlined-container-color: var(--mat-sys-surface-container-lowest);
      padding-top: 8px;
    }

    .caption {
      margin: 0;
      font: var(--mat-sys-label-large);
      color: var(--mat-sys-on-surface-variant);
    }

    .totals {
      display: flex;
      align-items: baseline;
      gap: 12px;
      margin-bottom: 16px;
    }

    .total {
      font: var(--mat-sys-headline-medium);
      font-variant-numeric: tabular-nums;
    }

    .count,
    .empty {
      color: var(--mat-sys-on-surface-variant);
    }

    .categories {
      display: grid;
      gap: 8px;
      margin: 0;
      padding: 0;
      list-style: none;
    }

    li {
      display: grid;
      grid-template-columns: minmax(96px, 140px) 1fr auto;
      align-items: center;
      gap: 12px;
    }

    .bar {
      height: 8px;
      border-radius: 4px;
      background: var(--mat-sys-surface-container-high);
      overflow: hidden;
    }

    .fill {
      display: block;
      height: 100%;
      border-radius: 4px;
      background: var(--mat-sys-primary);
    }

    .amount {
      font-variant-numeric: tabular-nums;
      text-align: right;
    }
  `,
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ExpenseSummaryCard {
  readonly summary = input.required<ExpenseSummary>();

  protected readonly rows = computed(() => {
    const categories = this.summary().byCategory;
    const largest = Math.max(...categories.map((category) => category.total), 0);

    return categories.map((category) => ({
      ...category,
      percent: largest > 0 ? Math.round((category.total / largest) * 100) : 0,
    }));
  });
}
