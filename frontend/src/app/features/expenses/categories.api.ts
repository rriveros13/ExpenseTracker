import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { CategoryResponse } from '../../core/models/api.models';

/** The category catalog (public endpoint). */
@Injectable({ providedIn: 'root' })
export class CategoriesApi {
  // Red phase stub: implemented in the next commit.
  list(): Observable<CategoryResponse[]> {
    throw new Error('Not implemented');
  }
}
