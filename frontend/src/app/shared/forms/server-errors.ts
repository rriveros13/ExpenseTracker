import { HttpErrorResponse } from '@angular/common/http';
import { FormGroup } from '@angular/forms';
import { ProblemDetails } from '../../core/models/api.models';

const GENERIC_MESSAGE = 'Something went wrong. Please try again.';
const OFFLINE_MESSAGE = 'Could not reach the server. Please try again.';

/** Problem details sent by the API with an HTTP error, if any. */
export function problemOf(error: unknown): ProblemDetails | null {
  if (!(error instanceof HttpErrorResponse)) {
    return null;
  }

  const body: unknown = error.error;
  return body !== null && typeof body === 'object' ? (body as ProblemDetails) : null;
}

/** One user-facing sentence for an error that is not tied to a form (e.g. a failed delete). */
export function describeError(error: unknown): string {
  if (error instanceof HttpErrorResponse && error.status === 0) {
    return OFFLINE_MESSAGE;
  }

  return problemOf(error)?.detail ?? GENERIC_MESSAGE;
}

/**
 * Shows the API's validation errors on the matching form controls (as a "server" error) and returns a
 * message for anything that cannot be placed on a field, or null when every error found its field.
 * The server remains the source of truth for business rules; client-side validators are only a convenience.
 */
export function applyServerErrors(form: FormGroup, error: unknown): string | null {
  const problem = problemOf(error);
  if (!problem?.errors) {
    return describeError(error);
  }

  const unplaced: string[] = [];
  for (const [field, messages] of Object.entries(problem.errors)) {
    const control = form.get(field);
    if (control) {
      control.setErrors({ server: messages[0] });
      control.markAsTouched();
    } else {
      unplaced.push(...messages);
    }
  }

  return unplaced.length > 0 ? unplaced.join(' ') : null;
}
