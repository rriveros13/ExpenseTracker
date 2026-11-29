import { CanActivateFn } from '@angular/router';

// Red phase stubs: implemented in the next commit.
export const authGuard: CanActivateFn = () => {
  throw new Error('Not implemented');
};

export const guestGuard: CanActivateFn = () => {
  throw new Error('Not implemented');
};
