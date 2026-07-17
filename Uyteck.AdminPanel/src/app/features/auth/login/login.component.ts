// ============================================================
// login.component.ts
// Step 11: 2FA second-step UI
// Step 12: MustChangePassword redirect
// Step 13: rememberMe properly sent to API
// ============================================================
import { Component, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterModule } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { CheckboxModule } from 'primeng/checkbox';
import { InputTextModule } from 'primeng/inputtext';
import { PasswordModule } from 'primeng/password';
import { MessageModule } from 'primeng/message';
import { AppFloatingConfigurator } from '@/app/layout/component/app.floatingconfigurator';
import { AuthApiService } from '../services/auth-api.service';
import { AuthService, CurrentUser } from '@/app/core/services/auth.service';
import { ToastService } from '@/app/core/services/toast.service';

@Component({
    selector: 'app-login',
    standalone: true,
    imports: [
        CommonModule, FormsModule, ReactiveFormsModule, RouterModule,
        ButtonModule, CheckboxModule, InputTextModule,
        PasswordModule, MessageModule, AppFloatingConfigurator
    ],
    template: `
        <app-floating-configurator />
        <div class="bg-surface-50 dark:bg-surface-950 flex items-center justify-center min-h-screen min-w-screen overflow-hidden">
            <div class="flex flex-col items-center justify-center w-full px-4">
                <div style="border-radius:56px;padding:0.3rem;background:linear-gradient(180deg,var(--primary-color) 10%,rgba(33,150,243,0) 30%)"
                     class="w-full max-w-[480px]">
                    <div class="w-full bg-surface-0 dark:bg-surface-900 py-14 px-8 sm:px-12" style="border-radius:53px">

                        <!-- Logo / Title — text-based, follows the active theme color -->
                        <div class="text-center mb-8">
                            @if (showTwoFactor()) {
                                <div class="flex items-center justify-center mb-4">
                                    <i class="pi pi-lock text-primary" style="font-size:3rem"></i>
                                </div>
                                <div class="text-surface-900 dark:text-surface-0 text-2xl font-bold mb-2">Two-Factor Authentication</div>
                                <span class="text-muted-color text-sm">Enter the 6-digit code from your authenticator app</span>
                            } @else {
                                <!-- Wordmark: "UY" in theme primary, "Tech" in surface text -->
                                <div class="text-5xl font-extrabold mb-1" style="letter-spacing:-0.03em;line-height:1">
                                    <span class="text-primary">UY</span><span class="text-surface-900 dark:text-surface-0">Tech</span>
                                    <span class="text-muted-color text-xl font-bold align-top">Ltd.</span>
                                </div>
                                <div class="text-surface-600 dark:text-surface-300 text-sm font-medium mb-4">
                                    Unified Vision Technology Limited
                                </div>
                                <div class="text-lg font-bold mb-3">
                                    <span class="text-surface-900 dark:text-surface-0">Vision Unified.</span>
                                    <span class="text-primary">Technology Amplified.</span>
                                </div>
                                <span class="text-muted-color text-sm">Sign in to your account</span>
                            }
                        </div>

                        <!-- Error banner -->
                        @if (errorMsg()) {
                            <p-message severity="error" [text]="errorMsg()!" styleClass="w-full mb-4" />
                        }

                        <!-- ── Step 1: Credentials form ────────────────────────── -->
                        @if (!showTwoFactor()) {
                            <form [formGroup]="form" (ngSubmit)="onSubmit()">
                                <div class="flex flex-col gap-5">

                                    <div>
                                        <label for="usernameOrEmail" class="block font-semibold mb-2 text-surface-900 dark:text-surface-0">
                                            Username or Email
                                        </label>
                                        <input pInputText id="usernameOrEmail" formControlName="usernameOrEmail"
                                               placeholder="Enter username or email" class="w-full"
                                               [class.ng-invalid]="isInvalid('usernameOrEmail')"
                                               [class.ng-dirty]="isInvalid('usernameOrEmail')" />
                                        @if (isInvalid('usernameOrEmail')) {
                                            <small class="text-red-500 text-xs mt-1">Username or email is required.</small>
                                        }
                                    </div>

                                    <div>
                                        <label for="password" class="block font-semibold mb-2 text-surface-900 dark:text-surface-0">
                                            Password
                                        </label>
                                        <p-password id="password" formControlName="password"
                                                    placeholder="Enter your password"
                                                    [toggleMask]="true" [feedback]="false"
                                                    styleClass="w-full" [fluid]="true"
                                                    [class.ng-invalid]="isInvalid('password')"
                                                    [class.ng-dirty]="isInvalid('password')" />
                                        @if (isInvalid('password')) {
                                            <small class="text-red-500 text-xs mt-1">Password is required.</small>
                                        }
                                    </div>

                                    <div class="flex items-center justify-between">
                                        <div class="flex items-center gap-2">
                                            <!-- Step 13: rememberMe is sent to API and affects token duration -->
                                            <p-checkbox formControlName="rememberMe" id="rememberMe" binary />
                                            <label for="rememberMe" class="text-sm cursor-pointer">Remember me (7 days)</label>
                                        </div>
                                        <a routerLink="/auth/forgot-password"
                                           class="text-sm text-primary font-medium cursor-pointer hover:underline">
                                            Forgot password?
                                        </a>
                                    </div>

                                    <p-button type="submit" label="Sign In" icon="pi pi-sign-in"
                                              styleClass="w-full" [loading]="loading()" [disabled]="loading()" />
                                </div>
                            </form>
                        }

                        <!-- ── Step 11: 2FA code form ──────────────────────────── -->
                        @if (showTwoFactor()) {
                            <div class="flex flex-col gap-5">
                                <div>
                                    <label for="totpCode" class="block font-semibold mb-2 text-surface-900 dark:text-surface-0">
                                        Authenticator Code
                                    </label>
                                    <input pInputText id="totpCode" [(ngModel)]="totpCode"
                                           placeholder="000000" maxlength="6" class="w-full text-center text-2xl tracking-widest"
                                           (keyup.enter)="onVerify2FA()" autocomplete="one-time-code" />
                                    <small class="text-muted-color text-xs mt-1 block">
                                        Open your authenticator app and enter the 6-digit code.
                                    </small>
                                </div>

                                <p-button label="Verify" icon="pi pi-check" styleClass="w-full"
                                          [loading]="loading()" [disabled]="loading() || totpCode.length !== 6"
                                          (click)="onVerify2FA()" />

                                <p-button label="Back to login" icon="pi pi-arrow-left"
                                          styleClass="w-full" severity="secondary"
                                          [disabled]="loading()" (click)="resetToLogin()" />
                            </div>
                        }

                    </div>
                </div>
            </div>
        </div>
    `
})
export class LoginComponent {
    private fb       = inject(FormBuilder);
    private authApi  = inject(AuthApiService);
    private authSvc  = inject(AuthService);
    private toast    = inject(ToastService);
    private router   = inject(Router);

    loading        = signal(false);
    errorMsg       = signal<string | null>(null);
    showTwoFactor  = signal(false);
    twoFactorToken = signal<string>('');
    totpCode       = '';

    form = this.fb.group({
        usernameOrEmail: ['', [Validators.required]],
        password:        ['', [Validators.required]],
        rememberMe:      [false]
    });

    isInvalid(field: string): boolean {
        const c = this.form.get(field);
        return !!(c?.invalid && (c.dirty || c.touched));
    }

    onSubmit(): void {
        if (this.form.invalid) { this.form.markAllAsTouched(); return; }

        this.loading.set(true);
        this.errorMsg.set(null);

        const { usernameOrEmail, password, rememberMe } = this.form.value;

        this.authApi.login({
            usernameOrEmail: usernameOrEmail!,
            password:        password!,
            rememberMe:      !!rememberMe   // Step 13: passed to API
        }).subscribe({
            next: res => {
                if (res.success) {
                    // Step 11: 2FA required — show TOTP input
                    if (res.data.requiresTwoFactor) {
                        this.twoFactorToken.set(res.data.twoFactorToken ?? '');
                        this.showTwoFactor.set(true);
                        this.loading.set(false);
                        return;
                    }
                    this.handleLoginSuccess(res.data);
                } else {
                    this.errorMsg.set(res.message || 'Login failed.');
                }
                this.loading.set(false);
            },
            error: err => {
                this.errorMsg.set(err?.error?.message ?? 'Login failed. Please try again.');
                this.loading.set(false);
            }
        });
    }

    // Step 11: Verify TOTP code
    onVerify2FA(): void {
        if (this.totpCode.length !== 6) return;

        this.loading.set(true);
        this.errorMsg.set(null);

        this.authApi.verify2FALogin({
            twoFactorToken: this.twoFactorToken(),
            code:           this.totpCode,
            rememberMe:     !!this.form.value.rememberMe
        }).subscribe({
            next: res => {
                if (res.success) {
                    this.handleLoginSuccess(res.data);
                } else {
                    this.errorMsg.set(res.message || '2FA verification failed.');
                }
                this.loading.set(false);
            },
            error: err => {
                this.errorMsg.set(err?.error?.message ?? 'Invalid code. Please try again.');
                this.loading.set(false);
            }
        });
    }

    resetToLogin(): void {
        this.showTwoFactor.set(false);
        this.twoFactorToken.set('');
        this.totpCode = '';
        this.errorMsg.set(null);
    }

    private handleLoginSuccess(data: any): void {
        const user: CurrentUser = {
            userId:                data.userId,
            username:              data.username,
            email:                 data.email,
            token:                 data.token,
            refreshToken:          data.refreshToken,
            expiresAt:             data.expiresAt,
            refreshTokenExpiresAt: data.refreshTokenExpiresAt,
            roles:                 data.roles,
            permissions:           data.permissions,
            menuPermissions:       data.menuPermissions,
            countryCode:           data.countryCode,
            languageCode:          data.languageCode
        };
        this.authSvc.setUser(user);
        this.toast.success(`Welcome back, ${user.username}!`);

        // Step 12: redirect to change-password page if required
        if (data.mustChangePassword) {
            this.router.navigate(['/auth/change-password']);
        } else {
            this.router.navigate(['/']);
        }
    }
}
