import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { ExpenseRequest, ExpenseResponse, ExpenseSummary, PagedList } from '../../core/models/api.models';

/** Filters for the expense list. `month` ("yyyy-MM") is optional. */
export interface ExpenseListQuery {
  month?: string | null;
  page: number;
  pageSize: number;
}

// Red phase stub: implemented in the next commit.
const notImplemented = (): never => {
  throw new Error('Not implemented');
};

/** HTTP access to the expenses endpoints. The auth interceptor adds the token. */
@Injectable({ providedIn: 'root' })
export class ExpensesApi {
  list(_query: ExpenseListQuery): Observable<PagedList<ExpenseResponse>> {
    return notImplemented();
  }

  get(_id: string): Observable<ExpenseResponse> {
    return notImplemented();
  }

  create(_request: ExpenseRequest): Observable<ExpenseResponse> {
    return notImplemented();
  }

  update(_id: string, _request: ExpenseRequest): Observable<ExpenseResponse> {
    return notImplemented();
  }

  delete(_id: string): Observable<void> {
    return notImplemented();
  }

  summary(_month?: string | null): Observable<ExpenseSummary> {
    return notImplemented();
  }
}
