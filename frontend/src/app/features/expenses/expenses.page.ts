import { BreakpointObserver } from '@angular/cdk/layout';
import { DatePipe, DecimalPipe } from '@angular/common';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { toObservable, toSignal } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDialog } from '@angular/material/dialog';
import { MatIconModule } from '@angular/material/icon';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSnackBar } from '@angular/material/snack-bar';
import { MatTableModule } from '@angular/material/table';
import { RouterLink } from '@angular/router';
import { catchError, filter, map, of, startWith, switchMap } from 'rxjs';
import { ExpenseResponse, PagedList } from '../../core/models/api.models';
import { describeError } from '../../shared/forms/server-errors';
import { ConfirmDialog, ConfirmDialogData } from '../../shared/ui/confirm-dialog';
import { ExpensesApi } from './expenses.api';

type ListState =
  | { status: 'loading' }
  | { status: 'loaded'; page: PagedList<ExpenseResponse> }
  | { status: 'error'; message: string };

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
  ],
  templateUrl: './expenses.page.html',
  styleUrl: './expenses.page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ExpensesPage {
  private readonly api = inject(ExpensesApi);
  private readonly dialog = inject(MatDialog);
  private readonly snackBar = inject(MatSnackBar);

  protected readonly displayedColumns = ['expenseDate', 'description', 'categoryName', 'amount', 'actions'];
  protected readonly pageSizeOptions = [5, 10, 25, 50];

  protected readonly page = signal(1);
  protected readonly pageSize = signal(10);
  private readonly reloads = signal(0);

  /** Phones get cards instead of a table. */
  protected readonly isHandset = toSignal(
    inject(BreakpointObserver)
      .observe('(max-width: 599.98px)')
      .pipe(map((result) => result.matches)),
    { initialValue: false },
  );

  // Any change of page, page size or an explicit reload fetches the list again; switchMap drops stale responses.
  private readonly query = computed(() => ({ page: this.page(), pageSize: this.pageSize(), reload: this.reloads() }));

  protected readonly state = toSignal(
    toObservable(this.query).pipe(
      switchMap(({ page, pageSize }) =>
        this.api.list({ page, pageSize }).pipe(
          map((result): ListState => ({ status: 'loaded', page: result })),
          catchError((error: unknown) => of<ListState>({ status: 'error', message: describeError(error) })),
          startWith<ListState>({ status: 'loading' }),
        ),
      ),
    ),
    { initialValue: { status: 'loading' } as ListState },
  );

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
          } else {
            this.reload();
          }
        },
        error: (error: unknown) => this.snackBar.open(describeError(error), 'Close', { duration: 5000 }),
      });
  }
}
