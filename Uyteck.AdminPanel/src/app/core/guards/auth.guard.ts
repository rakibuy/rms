/**
 * Auth Guard
 * Protects routes that require authentication using AuthService.
 */
import { CanActivateFn, Router } from '@angular/router';
import { inject } from '@angular/core';
import { AuthService } from '@/app/core/services/auth.service';

export const authGuard: CanActivateFn = (_route, _state) => {
    const auth   = inject(AuthService);
    const router = inject(Router);

    if (auth.isLoggedIn()) {
        return true;
    }

    router.navigate(['/auth/login']);
    return false;
};
