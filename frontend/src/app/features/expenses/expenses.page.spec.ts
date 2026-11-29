import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { MatSnackBar } from '@angular/material/snack-bar';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { ExpenseResponse, PagedList } from '../../core/models/api.models';
import { ExpensesApi } from './expenses.api';
import { ExpensesPage } from './expenses.page';

describe('ExpensesPage', () => {
  const expense = (id: string, description: string): ExpenseResponse => ({
    id,
    categoryId: 'category-1',
    categoryName: 'Food',
    description,
    amount: 25.5,
    expenseDate: '2026-11-27',
    createdAt: '2026-11-27T10:00:00Z',
    updatedAt: '2026-11-27T10:00:00Z',
  });

  const pageOf = (items: ExpenseResponse[], totalCount = items.length): PagedList<ExpenseResponse> => ({
    items,
    page: 1,
    pageSize: 10,
    totalCount,
    totalPages: Math.ceil(totalCount / 10),
  });

  const api = { list: vi.fn(), delete: vi.fn() };
  const dialog = { open: vi.fn() };
  const snackBar = { open: vi.fn() };

  const confirmDialogAnswers = (answer: boolean) => dialog.open.mockReturnValue({ afterClosed: () => of(answer) });

  const setup = async () => {
    TestBed.configureTestingModule({
      imports: [ExpensesPage],
      providers: [
        provideRouter([]),
        { provide: ExpensesApi, useValue: api },
        { provide: MatDialog, useValue: dialog },
        { provide: MatSnackBar, useValue: snackBar },
      ],
    });

    const fixture = TestBed.createComponent(ExpensesPage);
    await fixture.whenStable();
    return { fixture, element: fixture.nativeElement as HTMLElement };
  };

  const click = async (fixture: ComponentFixture<ExpensesPage>, selector: string) => {
    (fixture.nativeElement as HTMLElement).querySelector<HTMLElement>(selector)!.click();
    await fixture.whenStable();
  };

  beforeEach(() => vi.resetAllMocks());

  it('shows the first page of expenses in a table', async () => {
    api.list.mockReturnValue(of(pageOf([expense('1', 'Supermarket'), expense('2', 'Taxi')])));

    const { element } = await setup();

    expect(api.list).toHaveBeenCalledWith({ page: 1, pageSize: 10 });
    expect(element.querySelectorAll('tr[mat-row]').length).toBe(2);
    expect(element.textContent).toContain('Supermarket');
    expect(element.textContent).toContain('25.50');
  });

  it('invites the user to add a first expense when there are none', async () => {
    api.list.mockReturnValue(of(pageOf([])));

    const { element } = await setup();

    expect(element.textContent).toContain('No expenses yet');
  });

  it('shows what went wrong and lets the user try again', async () => {
    api.list
      .mockReturnValueOnce(throwError(() => new HttpErrorResponse({ status: 0 })))
      .mockReturnValueOnce(of(pageOf([expense('1', 'Supermarket')])));

    const { fixture, element } = await setup();
    expect(element.querySelector('[role="alert"]')?.textContent).toContain('Could not reach the server.');

    await click(fixture, '[role="alert"] button');

    expect(element.textContent).toContain('Supermarket');
  });

  it('deletes an expense after confirmation and reloads the list', async () => {
    api.list.mockReturnValue(of(pageOf([expense('1', 'Supermarket')])));
    api.delete.mockReturnValue(of(undefined));
    confirmDialogAnswers(true);
    const { fixture } = await setup();

    await click(fixture, 'button[aria-label="Delete Supermarket"]');

    expect(api.delete).toHaveBeenCalledWith('1');
    expect(api.list).toHaveBeenCalledTimes(2);
    expect(snackBar.open).toHaveBeenCalledWith('Expense deleted.', 'Close', { duration: 3000 });
  });

  it('keeps the expense when the deletion is cancelled', async () => {
    api.list.mockReturnValue(of(pageOf([expense('1', 'Supermarket')])));
    confirmDialogAnswers(false);
    const { fixture } = await setup();

    await click(fixture, 'button[aria-label="Delete Supermarket"]');

    expect(api.delete).not.toHaveBeenCalled();
  });

  it('loads the next page from the paginator', async () => {
    api.list.mockReturnValue(of(pageOf([expense('1', 'Supermarket')], 25)));
    const { fixture } = await setup();

    await click(fixture, 'button[aria-label="Next page"]');

    expect(api.list).toHaveBeenLastCalledWith({ page: 2, pageSize: 10 });
  });
});
