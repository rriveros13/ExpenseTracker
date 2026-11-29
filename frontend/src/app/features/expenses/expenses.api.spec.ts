import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ExpenseRequest } from '../../core/models/api.models';
import { CategoriesApi } from './categories.api';
import { ExpensesApi } from './expenses.api';

describe('ExpensesApi', () => {
  const request: ExpenseRequest = {
    categoryId: 'category-1',
    description: 'Groceries',
    amount: 25.5,
    expenseDate: '2026-11-28',
  };

  let api: ExpensesApi;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    api = TestBed.inject(ExpensesApi);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('lists a page of expenses', () => {
    api.list({ page: 2, pageSize: 10 }).subscribe();

    const call = http.expectOne((r) => r.url === '/api/expenses');
    expect(call.request.method).toBe('GET');
    expect(call.request.params.get('page')).toBe('2');
    expect(call.request.params.get('pageSize')).toBe('10');
    expect(call.request.params.has('month')).toBe(false);
  });

  it('filters the list by month when one is given', () => {
    api.list({ month: '2026-11', page: 1, pageSize: 10 }).subscribe();

    expect(http.expectOne((r) => r.url === '/api/expenses').request.params.get('month')).toBe('2026-11');
  });

  it('gets one expense by id', () => {
    api.get('expense-1').subscribe();

    expect(http.expectOne('/api/expenses/expense-1').request.method).toBe('GET');
  });

  it('creates an expense', () => {
    api.create(request).subscribe();

    const call = http.expectOne('/api/expenses');
    expect(call.request.method).toBe('POST');
    expect(call.request.body).toEqual(request);
  });

  it('replaces an expense', () => {
    api.update('expense-1', request).subscribe();

    const call = http.expectOne('/api/expenses/expense-1');
    expect(call.request.method).toBe('PUT');
    expect(call.request.body).toEqual(request);
  });

  it('deletes an expense', () => {
    api.delete('expense-1').subscribe();

    expect(http.expectOne('/api/expenses/expense-1').request.method).toBe('DELETE');
  });

  it('escapes ids so they cannot change the path', () => {
    api.get('../users/me').subscribe();

    http.expectOne('/api/expenses/..%2Fusers%2Fme');
  });

  it('gets the summary of the current month when no month is given', () => {
    api.summary().subscribe();

    const call = http.expectOne((r) => r.url === '/api/expenses/summary');
    expect(call.request.method).toBe('GET');
    expect(call.request.params.has('month')).toBe(false);
  });

  it('gets the summary of a given month', () => {
    api.summary('2026-10').subscribe();

    expect(http.expectOne((r) => r.url === '/api/expenses/summary').request.params.get('month')).toBe('2026-10');
  });
});

describe('CategoriesApi', () => {
  it('lists the category catalog', () => {
    TestBed.configureTestingModule({ providers: [provideHttpClient(), provideHttpClientTesting()] });
    const http = TestBed.inject(HttpTestingController);

    TestBed.inject(CategoriesApi).list().subscribe();

    expect(http.expectOne('/api/categories').request.method).toBe('GET');
    http.verify();
  });
});
