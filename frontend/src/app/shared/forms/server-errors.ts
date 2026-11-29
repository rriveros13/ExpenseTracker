import { FormGroup } from '@angular/forms';
import { ProblemDetails } from '../../core/models/api.models';

// Red phase stubs: implemented in the next commit.

/** Problem details sent by the API with an HTTP error, if any. */
export function problemOf(_error: unknown): ProblemDetails | null {
  throw new Error('Not implemented');
}

/**
 * Shows the API's validation errors on the matching form controls and returns a message for anything
 * that cannot be placed on a field (or null when every error found its field).
 */
export function applyServerErrors(_form: FormGroup, _error: unknown): string | null {
  throw new Error('Not implemented');
}
