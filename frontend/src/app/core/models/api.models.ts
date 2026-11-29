// Shapes of the API's JSON contracts (camelCase, as serialized by ASP.NET Core).

export interface UserResponse {
  id: string;
  email: string;
  displayName: string;
  createdAt: string;
}

export interface RegisterRequest {
  email: string;
  displayName: string;
  password: string;
}

export interface LoginRequest {
  email: string;
  password: string;
}

export interface LoginResponse {
  accessToken: string;
  /** ISO 8601 date-time. */
  expiresAt: string;
  user: UserResponse;
}

export interface CategoryResponse {
  id: string;
  name: string;
}

export interface ExpenseRequest {
  categoryId: string | null;
  description: string;
  amount: number | null;
  /** yyyy-MM-dd */
  expenseDate: string | null;
}

export interface ExpenseResponse {
  id: string;
  categoryId: string;
  categoryName: string;
  description: string;
  amount: number;
  /** yyyy-MM-dd */
  expenseDate: string;
  createdAt: string;
  updatedAt: string;
}

export interface PagedList<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface CategoryTotal {
  categoryId: string;
  categoryName: string;
  total: number;
  count: number;
}

export interface ExpenseSummary {
  /** yyyy-MM */
  month: string;
  total: number;
  count: number;
  byCategory: CategoryTotal[];
}

/** RFC 9457 problem details, as returned by the API for every error. */
export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  /** Stable machine-readable error code, e.g. "users.email.already_in_use". */
  code?: string;
  /** Validation errors keyed by request field, e.g. { "amount": ["Amount must be greater than zero."] }. */
  errors?: Record<string, string[]>;
}
