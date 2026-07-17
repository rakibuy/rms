// ============================================================
// auth.service.ts
// Manages JWT tokens, current user state, and session.
// ============================================================
import { Injectable, signal, computed } from '@angular/core';
import { Router } from '@angular/router';

export interface CurrentUser {
    userId: number;
    username: string;
    email: string;
    token: string;
    refreshToken: string;
    expiresAt: string;
    refreshTokenExpiresAt: string;
    roles: string[];
    permissions: string[];
    menuPermissions: MenuPermission[];
    countryCode: string;
    languageCode: string;
}

export interface MenuPermission {
    menuId: number;
    menuTitle: string;
    menuUrl: string;
    menuIcon: string;
    permissions: string[];
}

const STORAGE_KEY = 'enterprise_user';

@Injectable({ providedIn: 'root' })
export class AuthService {
    private readonly _currentUser = signal<CurrentUser | null>(this._loadFromStorage());

    readonly currentUser = this._currentUser.asReadonly();
    readonly isLoggedIn  = computed(() => !!this._currentUser());
    readonly token       = computed(() => this._currentUser()?.token ?? null);
    readonly refreshToken = computed(() => this._currentUser()?.refreshToken ?? null);

    constructor(private router: Router) {}

    setUser(user: CurrentUser): void {
        this._currentUser.set(user);
        localStorage.setItem(STORAGE_KEY, JSON.stringify(user));
    }

    updateToken(token: string, refreshToken: string, expiresAt: string): void {
        const user = this._currentUser();
        if (user) {
            // Step 2: also update refreshToken so future refresh calls use the rotated token
            const updated: CurrentUser = { ...user, token, refreshToken, expiresAt };
            this.setUser(updated);
        }
    }

    clearUser(): void {
        this._currentUser.set(null);
        localStorage.removeItem(STORAGE_KEY);
    }

    logout(): void {
        this.clearUser();
        this.router.navigate(['/auth/login']);
    }

    hasPermission(menuUrl: string, permission: string): boolean {
        const user = this._currentUser();
        if (!user) return false;
        const menu = user.menuPermissions.find(m => m.menuUrl === menuUrl);
        return menu?.permissions.includes(permission) ?? false;
    }

    isTokenExpired(): boolean {
        return this._isJwtExpired(this._currentUser()?.token ?? '');
    }

    private _isJwtExpired(token: string): boolean {
        if (!token) return true;
        try {
            const payload = JSON.parse(atob(token.split('.')[1]));
            return Date.now() >= payload.exp * 1000;
        } catch {
            return true;
        }
    }

    private _loadFromStorage(): CurrentUser | null {
        try {
            const raw = localStorage.getItem(STORAGE_KEY);
            if (!raw) return null;
            const user = JSON.parse(raw) as CurrentUser;
            // Clear stale/expired tokens immediately on load — prevents
            // ghost sessions that fail API calls silently.
            if (this._isJwtExpired(user.token)) {
                localStorage.removeItem(STORAGE_KEY);
                return null;
            }
            return user;
        } catch {
            return null;
        }
    }
}
