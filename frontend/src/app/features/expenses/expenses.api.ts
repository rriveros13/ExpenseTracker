import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { ExpenseRequest, ExpenseResponse, ExpenseSummary, PagedList } from '../../core/models/api.models';

/** Filters for the expense list. `month` ("yyyy-MM") is optional. */
export interface ExpenseListQuery {
  month?: string | null;
  page: number;
  pageSize: number;
}

const BASE_URL = '/api/expenses';

/** HTTP access to the expenses endpoints. The auth interceptor adds the token. */
@Injectable({ providedIn: 'root' })
export class ExpensesApi {
  private readonly http = inject(HttpClient);

  list(query: ExpenseListQuery): Observable<PagedList<ExpenseResponse>> {
    let params = new HttpParams().set('page', query.page).set('pageSize', query.pageSize);
    if (query.month) {
      params = params.set('month', query.month);
    }

    return this.http.get<PagedList<ExpenseResponse>>(BASE_URL, { params });
  }

  get(id: string): Observable<ExpenseResponse> {
    return this.http.get<ExpenseResponse>(urlFor(id));
  }

  create(request: ExpenseRequest): Observable<ExpenseResponse> {
    return this.http.post<ExpenseResponse>(BASE_URL, request);
  }

  update(id: string, request: ExpenseRequest): Observable<ExpenseResponse> {
    return this.http.put<ExpenseResponse>(urlFor(id), request);
  }

  delete(id: string): Observable<void> {
    return this.http.delete<void>(urlFor(id));
  }

  summary(month?: string | null): Observable<ExpenseSummary> {
    const params = month ? new HttpParams().set('month', month) : undefined;
    return this.http.get<ExpenseSummary>(`${BASE_URL}/summary`, { params });
  }
}

/** Ids are escaped so a value like "../users/me" can never change which endpoint is called. */
function urlFor(id: string): string {
  return `${BASE_URL}/${encodeURIComponent(id)}`;
}
