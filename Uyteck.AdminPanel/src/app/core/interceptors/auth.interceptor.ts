/**
 * HTTP Auth Interceptor
 * - Attaches Bearer token to all outgoing requests.
 * - Step 2: On 401, tries to refresh the token once before logging out.
 * - On refresh failure or second 401, redirects to login.
 */
import { HttpInterceptorFn, HttpStatusCode } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, switchMap, throwError } from 'rxjs';
import { AuthService } from '@/app/core/services/auth.service';
import { AuthApiService } from '@/app/features/auth/services/auth-api.service';

export const authInterceptor: HttpInterceptorFn = (req, next) => {
    const auth    = inject(AuthService);
    const authApi = inject(AuthApiService);
    const token   = auth.token();

    const authReq = token
        ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
        : req;

    return next(authReq).pipe(
        catchError(err => {
            // Don't retry refresh-token calls — prevents infinite loop
            const isRefreshCall = req.url.includes('/auth/refresh-token');
            const is401         = err.status === HttpStatusCode.Unauthorized;

            if (is401 && !isRefreshCall) {
                const refreshToken = auth.refreshToken();

                if (refreshToken) {
                    // Attempt silent token refresh
                    return authApi.refreshToken({ refreshToken }).pipe(
                        switchMap(res => {
                            if (res.success && res.data?.token) {
                                auth.updateToken(res.data.token, res.data.refreshToken, res.data.expiresAt);
                                // Retry the original request with the new token
                                const retryReq = req.clone({
                                    setHeaders: { Authorization: `Bearer ${res.data.token}` }
                                });
                                return next(retryReq);
                            }
                            auth.logout();
                            return throwError(() => err);
                        }),
                        catchError(() => {
                            auth.logout();
                            return throwError(() => err);
                        })
                    );
                }

                auth.logout();
            }

            return throwError(() => err);
        })
    );
};
