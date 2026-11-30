import { BreakpointObserver } from '@angular/cdk/layout';
import { DatePipe, DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, input, linkedSignal, signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSnackBar } from '@angular/material/snack-bar';
import { MatTableModule } from '@angular/material/table';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { catchError, filter, map, Observable, of, startWith, switchMap } from 'rxjs';
import { ExpenseResponse, ExpenseSummary, PagedList } from '../../core/models/api.models';
import { describeError } from '../../shared/forms/server-errors';
import { ConfirmDialog, ConfirmDialogData } from '../../shared/ui/confirm-dialog';
import { ExpenseSummaryCard } from './expense-summary';
import { ExpensesApi } from './expenses.api';
import { addMonths, currentMonth, EARLIEST_MONTH, isMonth, monthLabel } from './month';

type LoadState<T> = { status: 'loading' } | { status: 'loaded'; value: T } | { status: 'error'; message: string };

/** Turns a request into loading → loaded | error states, so the template can show each one. */
function toLoadState<T>(request: Observable<T>): Observable<LoadState<T>> {
  return request.pipe(
    map((value): LoadState<T> => ({ status: 'loaded', value })),
    catchError((error: unknown) => of<LoadState<T>>({ status: 'error', message: describeError(error) })),
    startWith<LoadState<T>>({ status: 'loading' }),
  );
}

@Component({
  selector: 'app-expenses-page',
  imports: [
    DatePipe,
    DecimalPipe,
    RouterLink,
    MatButtonModule,
    MatCardModule,
    MatIconModule,
    MatPaginatorModule,
    MatProgressBarModule,
    MatTableModule,
    ExpenseSummaryCard,
  ],
  templateUrl: './expenses.page.html',
  styleUrl: './expenses.page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ExpensesPage {
  private readonly api = inject(ExpensesApi);
  private readonly dialog = inject(MatDialog);
  private readonly snackBar = inject(MatSnackBar);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  /** ?month=yyyy-MM. Kept in the URL so a month can be bookmarked and survives a login redirect. */
  readonly month = input<string>();

  protected readonly displayedColumns = ['expenseDate', 'description', 'categoryName', 'amount', 'actions'];
  protected readonly pageSizeOptions = [5, 10, 25, 50];

  /** A missing or malformed month in the URL falls back to the current month. */
  protected readonly selectedMonth = computed(() => {
    const month = this.month();
    return isMonth(month) ? month : currentMonth();
  });
  protected readonly selectedMonthLabel = computed(() => monthLabel(this.selectedMonth()));
  protected readonly isLatestMonth = computed(() => this.selectedMonth() >= currentMonth());
  protected readonly isEarliestMonth = computed(() => this.selectedMonth() <= EARLIEST_MONTH);

  /** Goes back to page 1 whenever the month changes, and can still be set by the paginator. */
  protected readonly page = linkedSignal({ source: this.selectedMonth, computation: () => 1 });
  protected readonly pageSize = signal(10);
  private readonly reloads = signal(0);

  /** Phones get cards instead of a table. */
  protected readonly isHandset = toSignal(
    inject(BreakpointObserver)
      .observe('(max-width: 599.98px)')
      .pipe(map((result) => result.matches)),
    { initialValue: false },
  );

  // Any change of month, page, page size or an explicit reload fetches again; switchMap drops stale responses.
  private readonly listQuery = computed(() => ({
    month: this.selectedMonth(),
    page: this.page(),
    pageSize: this.pageSize(),
    reload: this.reloads(),
  }));

  private readonly summaryQuery = computed(() => ({ month: this.selectedMonth(), reload: this.reloads() }));

  protected readonly list = toSignal(
    toObservable(this.listQuery).pipe(
      switchMap(({ month, page, pageSize }) => toLoadState(this.api.list({ month, page, pageSize }))),
    ),
    { initialValue: { status: 'loading' } as LoadState<PagedList<ExpenseResponse>> },
  );

  protected readonly summary = toSignal(
    toObservable(this.summaryQuery).pipe(switchMap(({ month }) => toLoadState(this.api.summary(month)))),
    { initialValue: { status: 'loading' } as LoadState<ExpenseSummary> },
  );

  protected showMonth(delta: number): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { month: addMonths(this.selectedMonth(), delta) },
      queryParamsHandling: 'merge',
    });
  }

  protected changePage(event: PageEvent): void {
    this.pageSize.set(event.pageSize);
    this.page.set(event.pageIndex + 1);
  }

  protected reload(): void {
    this.reloads.update((count) => count + 1);
  }

  protected confirmDelete(expense: ExpenseResponse, itemsOnPage: number): void {
    const data: ConfirmDialogData = {
      title: 'Delete expense?',
      message: `"${expense.description}" will be deleted. This cannot be undone.`,
      confirmText: 'Delete',
    };

    this.dialog
      .open(ConfirmDialog, { data })
      .afterClosed()
      .pipe(
        filter((confirmed) => confirmed === true),
        switchMap(() => this.api.delete(expense.id)),
      )
      .subscribe({
        next: () => {
          this.snackBar.open('Expense deleted.', 'Close', { duration: 3000 });

          // Deleting the last item of a page moves back one page instead of showing an empty one.
          if (itemsOnPage === 1 && this.page() > 1) {
            this.page.update((page) => page - 1);
          }

          // The summary changes too, so both are reloaded.
          this.reload();
        },
        error: (error: unknown) => this.snackBar.open(describeError(error), 'Close', { duration: 5000 }),
      });
  }
}
