import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatSnackBar } from '@angular/material/snack-bar';
import { provideRouter, Router } from '@angular/router';
import { of, throwError } from 'rxjs';
import { ExpenseResponse } from '../../core/models/api.models';
import { CategoriesApi } from './categories.api';
import { ExpenseFormPage, todayAsIsoDate } from './expense-form.page';
import { ExpensesApi } from './expenses.api';

describe('ExpenseFormPage', () => {
  const expensesApi = { get: vi.fn(), create: vi.fn(), update: vi.fn() };
  const categoriesApi = { list: vi.fn() };
  const snackBar = { open: vi.fn() };

  const stored: ExpenseResponse = {
    id: 'expense-1',
    categoryId: 'food',
    categoryName: 'Food',
    description: 'Supermarket',
    amount: 82.4,
    expenseDate: '2026-11-27',
    createdAt: '2026-11-27T10:00:00Z',
    updatedAt: '2026-11-27T10:00:00Z',
  };

  const setup = async (id?: string) => {
    categoriesApi.list.mockReturnValue(of([{ id: 'food', name: 'Food' }, { id: 'transport', name: 'Transport' }]));
    TestBed.configureTestingModule({
      imports: [ExpenseFormPage],
      providers: [
        provideRouter([]),
        { provide: ExpensesApi, useValue: expensesApi },
        { provide: CategoriesApi, useValue: categoriesApi },
        { provide: MatSnackBar, useValue: snackBar },
      ],
    });

    const fixture = TestBed.createComponent(ExpenseFormPage);
    if (id) {
      fixture.componentRef.setInput('id', id);
    }
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigateByUrl').mockResolvedValue(true);
    await fixture.whenStable();

    return { fixture, navigate, element: fixture.nativeElement as HTMLElement };
  };

  const input = (element: HTMLElement, control: string) =>
    element.querySelector<HTMLInputElement>(`input[formcontrolname="${control}"]`)!;

  const type = (element: HTMLElement, control: string, value: string) => {
    const field = input(element, control);
    field.value = value;
    field.dispatchEvent(new Event('input'));
  };

  // mat-select needs an overlay to pick an option; setting the control is enough to test the page's logic.
  const chooseCategory = (fixture: ComponentFixture<ExpenseFormPage>, categoryId: string) =>
    fixture.componentInstance['form'].controls.categoryId.setValue(categoryId);

  const submit = async (fixture: ComponentFixture<ExpenseFormPage>) => {
    (fixture.nativeElement as HTMLElement).querySelector('form')!.dispatchEvent(new Event('submit'));
    await fixture.whenStable();
  };

  beforeEach(() => vi.resetAllMocks());

  it('starts with today as the date', async () => {
    const { element } = await setup();

    expect(input(element, 'expenseDate').value).toBe(todayAsIsoDate());
  });

  it('does not call the API while the form is invalid', async () => {
    const { fixture, element } = await setup();

    await submit(fixture);

    expect(element.textContent).toContain('Description is required.');
    expect(element.textContent).toContain('Amount is required.');
    expect(expensesApi.create).not.toHaveBeenCalled();
  });

  it('creates an expense with the form values and goes back to the list', async () => {
    const { fixture, element, navigate } = await setup();
    expensesApi.create.mockReturnValue(of(stored));

    type(element, 'description', 'Supermarket');
    type(element, 'amount', '82.40');
    chooseCategory(fixture, 'food');
    await submit(fixture);

    expect(expensesApi.create).toHaveBeenCalledWith({
      description: 'Supermarket',
      amount: 82.4,
      expenseDate: todayAsIsoDate(),
      categoryId: 'food',
    });
    expect(snackBar.open).toHaveBeenCalledWith('Expense saved.', 'Close', { duration: 3000 });
    expect(navigate).toHaveBeenCalledWith('/expenses');
  });

  it('loads the expense when editing and saves the changes with its id', async () => {
    expensesApi.get.mockReturnValue(of(stored));
    expensesApi.update.mockReturnValue(of(stored));
    const { fixture, element, navigate } = await setup('expense-1');

    expect(expensesApi.get).toHaveBeenCalledWith('expense-1');
    expect(input(element, 'description').value).toBe('Supermarket');

    type(element, 'amount', '90');
    await submit(fixture);

    expect(expensesApi.update).toHaveBeenCalledWith('expense-1', {
      description: 'Supermarket',
      amount: 90,
      expenseDate: '2026-11-27',
      categoryId: 'food',
    });
    expect(navigate).toHaveBeenCalledWith('/expenses');
  });

  it('shows the API validation errors next to their fields', async () => {
    const { fixture, element } = await setup();
    expensesApi.create.mockReturnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 400,
            error: { status: 400, errors: { expenseDate: ['Expense date cannot be in the future.'] } },
          }),
      ),
    );

    type(element, 'description', 'Supermarket');
    type(element, 'amount', '82.40');
    chooseCategory(fixture, 'food');
    await submit(fixture);

    expect(element.querySelector('mat-error')?.textContent).toContain('Expense date cannot be in the future.');
  });

  it('hides the form when the expense cannot be loaded, so nothing can overwrite it unseen', async () => {
    expensesApi.get.mockReturnValue(throwError(() => new HttpErrorResponse({ status: 500 })));

    const { element } = await setup('expense-1');

    expect(element.querySelector('form')).toBeNull();
    expect(element.querySelector('[role="alert"]')?.textContent).toContain('Something went wrong');
    expect(expensesApi.update).not.toHaveBeenCalled();
  });

  it('shows the form after a successful retry', async () => {
    expensesApi.get
      .mockReturnValueOnce(throwError(() => new HttpErrorResponse({ status: 0 })))
      .mockReturnValueOnce(of(stored));
    const { fixture, element } = await setup('expense-1');

    element.querySelector<HTMLButtonElement>('[role="alert"] button')!.click();
    await fixture.whenStable();

    expect(expensesApi.get).toHaveBeenCalledTimes(2);
    expect(input(element, 'description').value).toBe('Supermarket');
  });

  it('tells the user when the expense to edit does not exist', async () => {
    expensesApi.get.mockReturnValue(throwError(() => new HttpErrorResponse({ status: 404 })));

    const { element } = await setup('missing');

    expect(element.querySelector('[role="alert"]')?.textContent).toContain('does not exist');
  });

  it('formats today with leading zeros', () => {
    expect(todayAsIsoDate(new Date(2026, 2, 5))).toBe('2026-03-05');
  });
});
