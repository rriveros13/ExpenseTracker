import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, inject, input, OnInit, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatSelectModule } from '@angular/material/select';
import { MatSnackBar } from '@angular/material/snack-bar';
import { Router, RouterLink } from '@angular/router';
import { catchError, of } from 'rxjs';
import { CategoryResponse, ExpenseRequest } from '../../core/models/api.models';
import { applyServerErrors, describeError } from '../../shared/forms/server-errors';
import { validationMessage } from '../../shared/forms/validation-message';
import { CategoriesApi } from './categories.api';
import { ExpensesApi } from './expenses.api';

/** Largest amount the API accepts (numeric(12,2)). */
const MAX_AMOUNT = 9_999_999_999.99;

/** Today's date on the user's device, as yyyy-MM-dd (the format of the API and of <input type="date">). */
export function todayAsIsoDate(now = new Date()): string {
  const month = String(now.getMonth() + 1).padStart(2, '0');
  const day = String(now.getDate()).padStart(2, '0');
  return `${now.getFullYear()}-${month}-${day}`;
}

/** Create (/expenses/new) and edit (/expenses/:id/edit) share this page. */
@Component({
  selector: 'app-expense-form-page',
  imports: [
    ReactiveFormsModule,
    RouterLink,
    MatButtonModule,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    MatProgressBarModule,
    MatSelectModule,
  ],
  templateUrl: './expense-form.page.html',
  styleUrl: './expense-form.page.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ExpenseFormPage implements OnInit {
  private readonly expensesApi = inject(ExpensesApi);
  private readonly router = inject(Router);
  private readonly snackBar = inject(MatSnackBar);

  /** Route parameter (:id); undefined when creating. */
  readonly id = input<string>();

  protected readonly isEditing = computed(() => !!this.id());
  protected readonly today = todayAsIsoDate();

  protected readonly categoriesFailed = signal(false);
  protected readonly categories = toSignal(
    inject(CategoriesApi)
      .list()
      .pipe(
        catchError(() => {
          this.categoriesFailed.set(true);
          return of<CategoryResponse[]>([]);
        }),
      ),
    { initialValue: [] as CategoryResponse[] },
  );

  // Same rules as the API so most mistakes are caught before a request; the API still has the final say.
  protected readonly form = new FormGroup({
    description: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.maxLength(200)] }),
    amount: new FormControl<number | null>(null, [Validators.required, Validators.min(0.01), Validators.max(MAX_AMOUNT)]),
    expenseDate: new FormControl(this.today, { nonNullable: true, validators: [Validators.required] }),
    categoryId: new FormControl<string | null>(null, Validators.required),
  });

  protected readonly loading = signal(false);
  protected readonly notFound = signal(false);
  /** Set when loading the expense to edit fails: the form stays hidden so it can't overwrite data the user never saw. */
  protected readonly loadError = signal<string | null>(null);
  protected readonly submitting = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly validationMessage = validationMessage;

  ngOnInit(): void {
    if (this.id()) {
      this.load();
    }
  }

  /** Loads the expense being edited. Also used by the "Try again" button. */
  protected load(): void {
    const id = this.id();
    if (!id) {
      return;
    }

    this.loading.set(true);
    this.loadError.set(null);
    this.expensesApi.get(id).subscribe({
      next: (expense) => {
        this.form.setValue({
          description: expense.description,
          amount: expense.amount,
          expenseDate: expense.expenseDate,
          categoryId: expense.categoryId,
        });
        this.loading.set(false);
      },
      error: (error: unknown) => {
        this.loading.set(false);
        if (error instanceof HttpErrorResponse && error.status === 404) {
          this.notFound.set(true);
        } else {
          this.loadError.set(describeError(error));
        }
      },
    });
  }

  protected submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    this.errorMessage.set(null);

    const request: ExpenseRequest = this.form.getRawValue();
    const id = this.id();
    const save$ = id ? this.expensesApi.update(id, request) : this.expensesApi.create(request);

    save$.subscribe({
      next: () => {
        this.snackBar.open('Expense saved.', 'Close', { duration: 3000 });
        void this.router.navigateByUrl('/expenses');
      },
      error: (error: unknown) => {
        this.submitting.set(false);
        if (error instanceof HttpErrorResponse && error.status === 404) {
          this.notFound.set(true);
          return;
        }

        this.errorMessage.set(applyServerErrors(this.form, error));
      },
    });
  }
}
