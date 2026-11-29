import { HttpErrorResponse } from '@angular/common/http';
import { FormControl, FormGroup } from '@angular/forms';
import { applyServerErrors, describeError, problemOf } from './server-errors';

describe('server errors', () => {
  const form = () =>
    new FormGroup({
      email: new FormControl(''),
      password: new FormControl(''),
    });

  const httpError = (status: number, body: unknown = null) =>
    new HttpErrorResponse({ status, error: body, statusText: 'Error' });

  describe('problemOf', () => {
    it('returns the problem details the API sent', () => {
      const problem = { status: 409, detail: 'Email is already registered.', code: 'users.email.already_in_use' };

      expect(problemOf(httpError(409, problem))).toEqual(problem);
    });

    it('returns null for errors that are not HTTP errors', () => {
      expect(problemOf(new Error('boom'))).toBeNull();
    });
  });

  describe('describeError', () => {
    it('uses the detail the API sent', () => {
      expect(describeError(httpError(404, { status: 404, detail: 'Expense was not found.' }))).toBe(
        'Expense was not found.',
      );
    });

    it('explains connection problems and falls back to a generic message', () => {
      expect(describeError(httpError(0))).toBe('Could not reach the server. Please try again.');
      expect(describeError(httpError(500))).toBe('Something went wrong. Please try again.');
    });
  });

  describe('applyServerErrors', () => {
    it('puts each validation message on its form control and returns null', () => {
      const target = form();
      const error = httpError(400, {
        status: 400,
        errors: { email: ['Email format is invalid.'], password: ['Password must be at least 8 characters.'] },
      });

      const remaining = applyServerErrors(target, error);

      expect(remaining).toBeNull();
      expect(target.controls.email.errors).toEqual({ server: 'Email format is invalid.' });
      expect(target.controls.password.errors).toEqual({ server: 'Password must be at least 8 characters.' });
      expect(target.controls.email.touched).toBe(true);
    });

    it('returns the messages of fields the form does not have', () => {
      const error = httpError(400, { status: 400, errors: { page: ['Page must be 1 or greater.'] } });

      expect(applyServerErrors(form(), error)).toBe('Page must be 1 or greater.');
    });

    it('returns the problem detail for errors that are not about a field', () => {
      const error = httpError(409, { status: 409, detail: 'Email is already registered.' });

      expect(applyServerErrors(form(), error)).toBe('Email is already registered.');
    });

    it('explains when the server could not be reached', () => {
      expect(applyServerErrors(form(), httpError(0))).toBe('Could not reach the server. Please try again.');
    });

    it('falls back to a generic message for unexpected errors', () => {
      expect(applyServerErrors(form(), httpError(500))).toBe('Something went wrong. Please try again.');
      expect(applyServerErrors(form(), new Error('boom'))).toBe('Something went wrong. Please try again.');
    });
  });
});
