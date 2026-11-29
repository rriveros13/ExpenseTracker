import { TestBed } from '@angular/core/testing';
import { ExpenseSummary } from '../../core/models/api.models';
import { ExpenseSummaryCard } from './expense-summary';

describe('ExpenseSummaryCard', () => {
  const render = async (summary: ExpenseSummary) => {
    const fixture = TestBed.createComponent(ExpenseSummaryCard);
    fixture.componentRef.setInput('summary', summary);
    await fixture.whenStable();
    return fixture.nativeElement as HTMLElement;
  };

  it('shows the month total, the number of expenses and one bar per category sized against the largest', async () => {
    const element = await render({
      month: '2026-11',
      total: 32,
      count: 3,
      byCategory: [
        { categoryId: 'food', categoryName: 'Food', total: 25, count: 2 },
        { categoryId: 'transport', categoryName: 'Transport', total: 7, count: 1 },
      ],
    });

    expect(element.querySelector('.total')?.textContent).toContain('32.00');
    expect(element.querySelector('.count')?.textContent).toContain('3 expenses');
    const fills = [...element.querySelectorAll<HTMLElement>('.fill')].map((fill) => fill.style.width);
    expect(fills).toEqual(['100%', '28%']);
    expect(element.textContent).toContain('Transport');
  });

  it('says so when the month has no expenses', async () => {
    const element = await render({ month: '2026-01', total: 0, count: 0, byCategory: [] });

    expect(element.textContent).toContain('No expenses this month.');
    expect(element.querySelector('.count')?.textContent).toContain('0 expenses');
  });

  it('uses the singular for a single expense', async () => {
    const element = await render({
      month: '2026-11',
      total: 12,
      count: 1,
      byCategory: [{ categoryId: 'health', categoryName: 'Health', total: 12, count: 1 }],
    });

    expect(element.querySelector('.count')?.textContent?.trim()).toBe('1 expense');
  });
});
