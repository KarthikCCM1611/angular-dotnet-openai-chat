import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { V3AuthService } from './v3-auth.service';

export const v3AuthGuard: CanActivateFn = async (_route, state) => {
  const authService = inject(V3AuthService);
  const router = inject(Router);

  try {
    if (await authService.loadCurrentUser()) {
      return true;
    }
    return router.createUrlTree(['/login'], {
      queryParams: { returnUrl: state.url }
    });
  } catch {
    return router.createUrlTree(['/login'], {
      queryParams: { returnUrl: state.url, authError: 'unavailable' }
    });
  }
};
