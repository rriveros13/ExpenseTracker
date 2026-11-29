import { AbstractControl } from '@angular/forms';

/**
 * Human-readable message for the first error of a form control, or null when it is valid.
 * Server errors (set by applyServerErrors) win, because they are the authoritative rule.
 */
export function validationMessage(control: AbstractControl, label: string): string | null {
  const errors = control.errors;
  if (!errors) {
    return null;
  }

  if (errors['server']) {
    return errors['server'] as string;
  }
  if (errors['required']) {
    return `${label} is required.`;
  }
  if (errors['email']) {
    return 'Enter a valid email address.';
  }
  if (errors['minlength']) {
    return `${label} must be at least ${errors['minlength'].requiredLength} characters.`;
  }
  if (errors['maxlength']) {
    return `${label} must be at most ${errors['maxlength'].requiredLength} characters.`;
  }
  if (errors['min']) {
    return `${label} must be at least ${errors['min'].min}.`;
  }
  if (errors['max']) {
    return `${label} must be at most ${errors['max'].max}.`;
  }

  return `${label} is invalid.`;
}
