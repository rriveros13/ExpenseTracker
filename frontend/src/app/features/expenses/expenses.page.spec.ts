import { HttpErrorResponse } from '@angular/common/http';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { MatSnackBar } from '@angular/material/snack-bar';
import { provideRouter, Router } from '@angular/router';
import { of, throwError } from 'rxjs';
import { ExpenseResponse, ExpenseSummary, PagedList } from '../../core/models/api.models';
import { ExpensesApi } from './expenses.api';
import { ExpensesPage } from './expenses.page';
import { addMonths, currentMonth } from './month';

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

  const summaryOf = (month: string, total = 25.5): ExpenseSummary => ({
    month,
    total,
    count: 1,
    byCategory: [{ categoryId: 'category-1', categoryName: 'Food', total, count: 1 }],
  });

  const api = { list: vi.fn(), delete: vi.fn(), summary: vi.fn() };
  const dialog = { open: vi.fn() };
  const snackBar = { open: vi.fn() };

  const confirmDialogAnswers = (answer: boolean) => dialog.open.mockReturnValue({ afterClosed: () => of(answer) });

  const setup = async (month?: string) => {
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
    if (month) {
      fixture.componentRef.setInput('month', month);
    }
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    await fixture.whenStable();
    return { fixture, navigate, element: fixture.nativeElement as HTMLElement };
  };

  const click = async (fixture: ComponentFixture<ExpensesPage>, selector: string) => {
    (fixture.nativeElement as HTMLElement).querySelector<HTMLElement>(selector)!.click();
    await fixture.whenStable();
  };

  beforeEach(() => {
    vi.resetAllMocks();
    api.summary.mockImplementation((month: string) => of(summaryOf(month)));
  });

  it("shows the current month's expenses in a table", async () => {
    api.list.mockReturnValue(of(pageOf([expense('1', 'Supermarket'), expense('2', 'Taxi')])));

    const { element } = await setup();

    expect(api.list).toHaveBeenCalledWith({ month: currentMonth(), page: 1, pageSize: 10 });
    expect(element.querySelectorAll('tr[mat-row]').length).toBe(2);
    expect(element.textContent).toContain('Supermarket');
    expect(element.textContent).toContain('25.50');
  });

  it('shows the summary of the selected month', async () => {
    api.list.mockReturnValue(of(pageOf([expense('1', 'Supermarket')])));

    const { element } = await setup('2026-10');

    expect(api.summary).toHaveBeenCalledWith('2026-10');
    expect(element.querySelector('.month-label')?.textContent).toContain('October 2026');
    expect(element.querySelector('app-expense-summary')?.textContent).toContain('25.50');
  });

  it('reads the month from the URL and ignores a malformed one', async () => {
    api.list.mockReturnValue(of(pageOf([])));

    await setup('2026-13');

    expect(api.list).toHaveBeenCalledWith({ month: currentMonth(), page: 1, pageSize: 10 });
  });

  it('moves to the previous month through the URL', async () => {
    api.list.mockReturnValue(of(pageOf([])));
    const { fixture, navigate } = await setup('2026-10');

    await click(fixture, 'button[aria-label="Previous month"]');

    expect(navigate).toHaveBeenCalledWith([], expect.objectContaining({ queryParams: { month: '2026-09' } }));
  });

  it('does not offer months in the future', async () => {
    api.list.mockReturnValue(of(pageOf([])));

    const { element } = await setup();

    expect(element.querySelector<HTMLButtonElement>('button[aria-label="Next month"]')!.disabled).toBe(true);
  });

  it('does not offer months before the earliest supported one', async () => {
    api.list.mockReturnValue(of(pageOf([])));

    const { element } = await setup('1900-01');

    expect(element.querySelector<HTMLButtonElement>('button[aria-label="Previous month"]')!.disabled).toBe(true);
  });

  it('offers the next month when looking at the past', async () => {
    api.list.mockReturnValue(of(pageOf([])));

    const { element } = await setup(addMonths(currentMonth(), -2));

    expect(element.querySelector<HTMLButtonElement>('button[aria-label="Next month"]')!.disabled).toBe(false);
  });

  it('invites the user to add an expense when the month has none', async () => {
    api.list.mockReturnValue(of(pageOf([])));

    const { element } = await setup('2026-01');

    expect(element.textContent).toContain('No expenses in January 2026.');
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

  it('deletes an expense after confirmation and reloads the list and the summary', async () => {
    api.list.mockReturnValue(of(pageOf([expense('1', 'Supermarket')])));
    api.delete.mockReturnValue(of(undefined));
    confirmDialogAnswers(true);
    const { fixture } = await setup();

    await click(fixture, 'button[aria-label="Delete Supermarket"]');

    expect(api.delete).toHaveBeenCalledWith('1');
    expect(api.list).toHaveBeenCalledTimes(2);
    expect(api.summary).toHaveBeenCalledTimes(2);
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

    expect(api.list).toHaveBeenLastCalledWith({ month: currentMonth(), page: 2, pageSize: 10 });
  });
});
