import { Routes } from '@angular/router';
import { authGuard, guestGuard } from './core/auth/auth.guards';

// Every page is lazy loaded: the browser only downloads the code of the pages that are visited.
export const routes: Routes = [
  {
    path: 'login',
    title: 'Log in · Expense Tracker',
    canActivate: [guestGuard],
    loadComponent: () => import('./features/auth/login.page').then((m) => m.LoginPage),
  },
  {
    path: 'register',
    title: 'Create account · Expense Tracker',
    canActivate: [guestGuard],
    loadComponent: () => import('./features/auth/register.page').then((m) => m.RegisterPage),
  },
  {
    path: '',
    canActivate: [authGuard],
    loadComponent: () => import('./core/layout/shell').then((m) => m.Shell),
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'expenses' },
      {
        path: 'expenses',
        title: 'My expenses · Expense Tracker',
        loadComponent: () => import('./features/expenses/expenses.page').then((m) => m.ExpensesPage),
      },
      {
        path: 'expenses/new',
        title: 'New expense · Expense Tracker',
        loadComponent: () => import('./features/expenses/expense-form.page').then((m) => m.ExpenseFormPage),
      },
      {
        path: 'expenses/:id/edit',
        title: 'Edit expense · Expense Tracker',
        loadComponent: () => import('./features/expenses/expense-form.page').then((m) => m.ExpenseFormPage),
      },
    ],
  },
  {
    path: '**',
    title: 'Page not found · Expense Tracker',
    loadComponent: () => import('./features/not-found/not-found.page').then((m) => m.NotFoundPage),
  },
];
