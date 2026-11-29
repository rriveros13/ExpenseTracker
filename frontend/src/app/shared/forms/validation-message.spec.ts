import { FormControl, Validators } from '@angular/forms';
import { validationMessage } from './validation-message';

describe('validationMessage', () => {
  it('returns null for a valid control', () => {
    expect(validationMessage(new FormControl('ok', Validators.required), 'Name')).toBeNull();
  });

  it('describes each built-in validator using the field label', () => {
    expect(validationMessage(new FormControl('', Validators.required), 'Email')).toBe('Email is required.');
    expect(validationMessage(new FormControl('x', Validators.email), 'Email')).toBe('Enter a valid email address.');
    expect(validationMessage(new FormControl('abc', Validators.minLength(8)), 'Password')).toBe(
      'Password must be at least 8 characters.',
    );
    expect(validationMessage(new FormControl('abcdef', Validators.maxLength(3)), 'Name')).toBe(
      'Name must be at most 3 characters.',
    );
    expect(validationMessage(new FormControl(0, Validators.min(0.01)), 'Amount')).toBe('Amount must be at least 0.01.');
  });

  it('prefers the message sent by the server', () => {
    const control = new FormControl('ana@example.com');
    control.setErrors({ server: 'Email is already registered.' });

    expect(validationMessage(control, 'Email')).toBe('Email is already registered.');
  });
});
