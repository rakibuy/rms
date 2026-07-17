/**
 * Step 14: Permission Guard
 * Factory function — returns a CanActivateFn that checks a specific permission on a menu URL.
 *
 * Usage in routes:
 *   canActivate: [permissionGuard('/users', 'READ')]
 */
import { CanActivateFn, Router } from '@angular/router';
import { inject } from '@angular/core';
import { AuthService } from '@/app/core/services/auth.service';

export function permissionGuard(menuUrl: string, permission: string): CanActivateFn {
    return (_route, _state) => {
        const auth   = inject(AuthService);
        const router = inject(Router);

        if (!auth.isLoggedIn()) {
            router.navigate(['/auth/login']);
            return false;
        }

        if (auth.hasPermission(menuUrl, permission)) {
            return true;
        }

        // Redirect to access-denied page (or dashboard) if permission missing
        router.navigate(['/access-denied']);
        return false;
    };
}
