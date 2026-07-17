// ============================================================
// app.profile-panel.ts
// Slide-in profile drawer: shows user info + change-password
// section with two modes:
//   1. Current password  → new password
//   2. Email OTP (6-digit) → new password
// ============================================================
import { Component, inject, effect, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { PasswordModule } from 'primeng/password';
import { LayoutService } from '@/app/layout/service/layout.service';
import { UserService } from '@/app/features/users/services/user.service';
import { AuthService } from '@/app/core/services/auth.service';
import { ToastService } from '@/app/core/services/toast.service';
import { UserProfileDto } from '@/app/features/users/models/user.models';
import { environment } from '@/environments/environment';
import { API } from '@/app/core/constants/api-endpoints';
import { ApiResponse } from '@/app/core/models/api-response.model';

type PwTab = 'current' | 'otp';
type OtpStep = 'send' | 'verify';

@Component({
    selector: 'app-profile-panel',
    standalone: true,
    imports: [CommonModule, FormsModule, ButtonModule, InputTextModule, PasswordModule],
    template: `
        <!-- Overlay backdrop -->
        <div
            class="right-sidebar-overlay"
            [class.visible]="layoutService.layoutState().profilePanelVisible"
            (click)="close()"
        ></div>

        <!-- Panel -->
        <div class="layout-right-sidebar" [class.active]="layoutService.layoutState().profilePanelVisible">

            <!-- Header -->
            <div class="rsp-header">
                <div class="rsp-header-title">
                    <i class="pi pi-user"></i>
                    <span>My Profile</span>
                </div>
                <button class="rsp-close-btn" (click)="close()" title="Close">
                    <i class="pi pi-times"></i>
                </button>
            </div>

            <!-- ─── Loading skeleton ─── -->
            @if (loading()) {
                <div class="pp-loading">
                    <div class="pp-skel-avatar"></div>
                    <div class="pp-skel-lines">
                        <div class="pp-skel-line" style="width:9rem"></div>
                        <div class="pp-skel-line" style="width:6rem;opacity:.6"></div>
                        <div class="pp-skel-line" style="width:12rem;opacity:.5"></div>
                    </div>
                </div>

            <!-- ─── Profile content ─── -->
            } @else if (profile()) {
                <div class="pp-body">

                    <!-- Avatar + name block -->
                    <div class="pp-hero">
                        <div class="pp-avatar" [style.background]="avatarColor(profile()!)">
                            {{ initials(profile()!) }}
                        </div>
                        <div class="pp-name-block">
                            <div class="pp-fullname">{{ profile()!.fullName || (profile()!.firstName + ' ' + profile()!.lastName) }}</div>
                            <div class="pp-username">&#64;{{ profile()!.username }}</div>
                            <span class="pp-status" [class.pp-status--active]="profile()!.isActive">
                                <i class="pi" [class.pi-check-circle]="profile()!.isActive" [class.pi-times-circle]="!profile()!.isActive"></i>
                                {{ profile()!.isActive ? 'Active' : 'Inactive' }}
                            </span>
                        </div>
                    </div>

                    <div class="pp-divider"></div>

                    <!-- Detail rows -->
                    <div class="pp-details">
                        <div class="pp-detail-row">
                            <span class="pp-detail-icon"><i class="pi pi-envelope"></i></span>
                            <div>
                                <div class="pp-detail-label">Email</div>
                                <div class="pp-detail-value">{{ profile()!.email }}</div>
                            </div>
                        </div>

                        @if (profile()!.countryCode) {
                            <div class="pp-detail-row">
                                <span class="pp-detail-icon"><i class="pi pi-globe"></i></span>
                                <div>
                                    <div class="pp-detail-label">Country</div>
                                    <div class="pp-detail-value">{{ profile()!.countryCode }}</div>
                                </div>
                            </div>
                        }

                        @if (profile()!.lastLoginAt) {
                            <div class="pp-detail-row">
                                <span class="pp-detail-icon"><i class="pi pi-clock"></i></span>
                                <div>
                                    <div class="pp-detail-label">Last Login</div>
                                    <div class="pp-detail-value">{{ profile()!.lastLoginAt | date:'dd MMM yyyy, HH:mm' }}</div>
                                </div>
                            </div>
                        }

                        @if (profile()!.createdAt) {
                            <div class="pp-detail-row">
                                <span class="pp-detail-icon"><i class="pi pi-calendar"></i></span>
                                <div>
                                    <div class="pp-detail-label">Member Since</div>
                                    <div class="pp-detail-value">{{ profile()!.createdAt | date:'dd MMM yyyy' }}</div>
                                </div>
                            </div>
                        }
                    </div>

                    <!-- Roles -->
                    @if (profile()!.roles.length) {
                        <div class="pp-divider"></div>
                        <div class="pp-roles">
                            <div class="pp-roles-label">
                                <i class="pi pi-shield"></i>
                                <span>Roles</span>
                            </div>
                            <div class="pp-roles-chips">
                                @for (role of profile()!.roles; track role) {
                                    <span class="pp-role-chip">{{ role }}</span>
                                }
                            </div>
                        </div>
                    }

                    <!-- ════ Change Password section ════ -->
                    <div class="pp-divider"></div>
                    <div class="pp-section-header" (click)="pwVisible = !pwVisible">
                        <div class="pp-section-title">
                            <i class="pi pi-lock"></i>
                            <span>Change Password</span>
                        </div>
                        <i class="pi pp-section-chevron"
                           [class.pi-chevron-down]="!pwVisible"
                           [class.pi-chevron-up]="pwVisible"></i>
                    </div>

                    @if (pwVisible) {
                        <div class="pw-card">

                            <!-- Tab switcher -->
                            <div class="pw-tabs">
                                <button class="pw-tab" [class.pw-tab--active]="pwTab === 'current'"
                                        (click)="switchTab('current')">
                                    <i class="pi pi-key"></i> Current Password
                                </button>
                                <button class="pw-tab" [class.pw-tab--active]="pwTab === 'otp'"
                                        (click)="switchTab('otp')">
                                    <i class="pi pi-envelope"></i> Email OTP
                                </button>
                            </div>

                            <!-- ── Tab 1: current password ── -->
                            @if (pwTab === 'current') {
                                <div class="pw-form">
                                    <div class="pw-field">
                                        <label>Current Password</label>
                                        <input pInputText type="password" [(ngModel)]="cp.current"
                                               placeholder="Enter current password" class="w-full" />
                                    </div>
                                    <div class="pw-field">
                                        <label>New Password</label>
                                        <input pInputText type="password" [(ngModel)]="cp.newPw"
                                               placeholder="New password" class="w-full" />
                                    </div>
                                    <div class="pw-field">
                                        <label>Confirm New Password</label>
                                        <input pInputText type="password" [(ngModel)]="cp.confirm"
                                               placeholder="Confirm new password" class="w-full" />
                                    </div>
                                    @if (pwError()) {
                                        <div class="pw-error-msg">
                                            <i class="pi pi-exclamation-triangle"></i> {{ pwError() }}
                                        </div>
                                    }
                                    <p-button
                                        label="Update Password"
                                        icon="pi pi-check"
                                        [loading]="pwLoading()"
                                        [disabled]="pwLoading()"
                                        styleClass="w-full"
                                        (onClick)="changeByCurrentPassword()"
                                    />
                                </div>
                            }

                            <!-- ── Tab 2: email OTP ── -->
                            @if (pwTab === 'otp') {
                                <div class="pw-form">

                                    @if (otpStep === 'send') {
                                        <p class="pw-otp-hint">
                                            <i class="pi pi-info-circle"></i>
                                            A 6-digit code will be sent to
                                            <strong>{{ profile()!.email }}</strong>.<br/>
                                            The code is valid for <strong>10 minutes</strong>.
                                        </p>
                                        <p-button
                                            label="Send OTP to Email"
                                            icon="pi pi-send"
                                            [loading]="pwLoading()"
                                            [disabled]="pwLoading()"
                                            styleClass="w-full"
                                            (onClick)="sendOtp()"
                                        />
                                    }

                                    @if (otpStep === 'verify') {
                                        <div class="pw-otp-sent-banner">
                                            <i class="pi pi-check-circle"></i>
                                            OTP sent to {{ profile()!.email }}
                                        </div>
                                        <div class="pw-field">
                                            <label>6-Digit OTP Code</label>
                                            <input pInputText [(ngModel)]="otp.code"
                                                   placeholder="Enter OTP" class="w-full pw-otp-input"
                                                   maxlength="6" inputmode="numeric" />
                                        </div>
                                        <div class="pw-field">
                                            <label>New Password</label>
                                            <input pInputText type="password" [(ngModel)]="otp.newPw"
                                                   placeholder="New password" class="w-full" />
                                        </div>
                                        <div class="pw-field">
                                            <label>Confirm New Password</label>
                                            <input pInputText type="password" [(ngModel)]="otp.confirm"
                                                   placeholder="Confirm new password" class="w-full" />
                                        </div>
                                        @if (pwError()) {
                                            <div class="pw-error-msg">
                                                <i class="pi pi-exclamation-triangle"></i> {{ pwError() }}
                                            </div>
                                        }
                                        <div class="pw-otp-actions">
                                            <p-button
                                                label="Verify & Update"
                                                icon="pi pi-check"
                                                [loading]="pwLoading()"
                                                [disabled]="pwLoading()"
                                                styleClass="flex-1"
                                                (onClick)="changeByOtp()"
                                            />
                                            <p-button
                                                label="Resend"
                                                icon="pi pi-refresh"
                                                severity="secondary"
                                                [outlined]="true"
                                                [loading]="pwLoading()"
                                                [disabled]="pwLoading()"
                                                (onClick)="sendOtp()"
                                            />
                                        </div>
                                    }
                                </div>
                            }
                        </div>
                    }

                    <!-- ════ Actions ════ -->
                    <div class="pp-divider"></div>
                    <div class="pp-actions">
                        <button class="pp-action-btn" (click)="logout()">
                            <i class="pi pi-sign-out"></i>
                            <span>Logout</span>
                        </button>
                    </div>

                </div>

            <!-- ─── Error state ─── -->
            } @else if (error()) {
                <div class="pp-error">
                    <i class="pi pi-exclamation-circle"></i>
                    <p>Could not load profile.</p>
                    <button class="pp-retry-btn" (click)="loadProfile()">Try again</button>
                </div>
            }

        </div>
    `,
    styles: [`
        :host { display: contents; }

        /* ── Loading skeleton ─────────────────────── */
        .pp-loading { display: flex; align-items: center; gap: 1rem; padding: 1.5rem; }
        .pp-skel-avatar {
            width: 3.5rem; height: 3.5rem; border-radius: 50%; flex-shrink: 0;
            background: var(--surface-border);
            animation: pp-pulse 1.4s ease-in-out infinite;
        }
        .pp-skel-lines { display: flex; flex-direction: column; gap: .5rem; flex: 1; }
        .pp-skel-line {
            height: .75rem; border-radius: 4px; background: var(--surface-border);
            animation: pp-pulse 1.4s ease-in-out infinite;
        }
        @keyframes pp-pulse { 0%,100%{opacity:1} 50%{opacity:.4} }

        /* ── Body wrapper ─────────────────────────── */
        .pp-body { padding: 1.25rem 1.5rem; display: flex; flex-direction: column; gap: 0; }

        /* ── Hero (avatar + name) ─────────────────── */
        .pp-hero { display: flex; align-items: center; gap: .875rem; padding-bottom: .25rem; }
        .pp-avatar {
            width: 3.5rem; height: 3.5rem; border-radius: 50%; flex-shrink: 0;
            display: flex; align-items: center; justify-content: center;
            color: #fff; font-size: 1.125rem; font-weight: 700;
            box-shadow: 0 2px 8px rgba(0,0,0,.15);
        }
        .pp-name-block { display: flex; flex-direction: column; gap: .2rem; min-width: 0; }
        .pp-fullname {
            font-size: .9375rem; font-weight: 700; color: var(--text-color);
            white-space: nowrap; overflow: hidden; text-overflow: ellipsis;
        }
        .pp-username { font-size: .75rem; color: var(--text-color-secondary); }
        .pp-status {
            display: inline-flex; align-items: center; gap: .25rem; width: fit-content;
            font-size: .68rem; font-weight: 600; padding: .15rem .45rem;
            border-radius: 999px; margin-top: .1rem;
            background: #fee2e2; color: #dc2626;
            i { font-size: .7rem; }
        }
        .pp-status--active { background: #dcfce7; color: #16a34a; }

        /* ── Divider ──────────────────────────────── */
        .pp-divider { height: 1px; background: var(--surface-border); margin: 1rem 0; }

        /* ── Details ──────────────────────────────── */
        .pp-details { display: flex; flex-direction: column; gap: .75rem; }
        .pp-detail-row { display: flex; align-items: flex-start; gap: .65rem; }
        .pp-detail-icon {
            width: 1.75rem; height: 1.75rem; border-radius: 6px; flex-shrink: 0;
            background: var(--surface-ground);
            display: flex; align-items: center; justify-content: center;
            i { font-size: .8rem; color: var(--text-color-secondary); }
        }
        .pp-detail-label {
            font-size: .6875rem; color: var(--text-color-secondary);
            font-weight: 600; text-transform: uppercase; letter-spacing: .05em;
        }
        .pp-detail-value {
            font-size: .8125rem; color: var(--text-color);
            font-weight: 500; margin-top: .1rem; word-break: break-all;
        }

        /* ── Roles ────────────────────────────────── */
        .pp-roles-label {
            display: flex; align-items: center; gap: .4rem; margin-bottom: .6rem;
            font-size: .6875rem; font-weight: 700; text-transform: uppercase;
            letter-spacing: .07em; color: var(--text-color-secondary);
            i { font-size: .8rem; }
        }
        .pp-roles-chips { display: flex; flex-wrap: wrap; gap: .35rem; }
        .pp-role-chip {
            display: inline-block; padding: .2rem .6rem; border-radius: 999px;
            font-size: .72rem; font-weight: 600;
            background: color-mix(in srgb, var(--p-primary-color) 12%, transparent);
            color: var(--p-primary-color);
            border: 1px solid color-mix(in srgb, var(--p-primary-color) 25%, transparent);
        }

        /* ── Section header (collapsible) ─────────── */
        .pp-section-header {
            display: flex; align-items: center; justify-content: space-between;
            cursor: pointer; user-select: none;
            padding: .3rem .1rem;
            border-radius: 6px;
            transition: background .15s;
        }
        .pp-section-header:hover { background: var(--surface-hover); }
        .pp-section-title {
            display: flex; align-items: center; gap: .4rem;
            font-size: .75rem; font-weight: 700; text-transform: uppercase;
            letter-spacing: .07em; color: var(--text-color-secondary);
            i { font-size: .8rem; }
        }
        .pp-section-chevron {
            font-size: .75rem; color: var(--text-color-secondary);
            transition: transform .2s;
        }

        /* ── Change password card ─────────────────── */
        .pw-card {
            background: var(--surface-ground);
            border: 1px solid var(--surface-border);
            border-radius: 10px;
            margin-top: .75rem;
            overflow: hidden;
        }

        /* ── Tabs ─────────────────────────────────── */
        .pw-tabs {
            display: flex;
            border-bottom: 1px solid var(--surface-border);
        }
        .pw-tab {
            flex: 1; display: flex; align-items: center; justify-content: center;
            gap: .35rem; padding: .55rem .5rem;
            font-size: .75rem; font-weight: 600;
            background: transparent; border: none; cursor: pointer;
            color: var(--text-color-secondary);
            transition: background .15s, color .15s;
            border-bottom: 2px solid transparent;
            margin-bottom: -1px;
        }
        .pw-tab:hover { background: var(--surface-hover); color: var(--text-color); }
        .pw-tab--active {
            color: var(--p-primary-color);
            border-bottom-color: var(--p-primary-color);
            background: color-mix(in srgb, var(--p-primary-color) 5%, transparent);
        }
        .pw-tab i { font-size: .8rem; }

        /* ── Form inside card ─────────────────────── */
        .pw-form {
            padding: .875rem;
            display: flex; flex-direction: column; gap: .65rem;
        }
        .pw-field {
            display: flex; flex-direction: column; gap: .3rem;
        }
        .pw-field label {
            font-size: .7rem; font-weight: 600; text-transform: uppercase;
            letter-spacing: .04em; color: var(--text-color-secondary);
        }
        :host ::ng-deep .pw-form .p-inputtext {
            font-size: .8125rem !important;
            padding: .4rem .6rem !important;
        }

        /* ── OTP specific ─────────────────────────── */
        .pw-otp-hint {
            font-size: .8125rem; color: var(--text-color-secondary);
            background: color-mix(in srgb, var(--p-primary-color) 6%, transparent);
            border: 1px solid color-mix(in srgb, var(--p-primary-color) 20%, transparent);
            border-radius: 8px; padding: .65rem .75rem; margin: 0;
            line-height: 1.5;
            i { color: var(--p-primary-color); margin-right: .25rem; }
        }
        .pw-otp-sent-banner {
            display: flex; align-items: center; gap: .4rem;
            font-size: .8rem; font-weight: 600; color: #16a34a;
            background: #dcfce7; border: 1px solid #bbf7d0;
            border-radius: 7px; padding: .4rem .65rem;
            i { font-size: .9rem; }
        }
        .pw-otp-input {
            font-family: monospace !important;
            font-size: 1.25rem !important;
            letter-spacing: .25em !important;
            text-align: center !important;
        }
        .pw-otp-actions {
            display: flex; gap: .5rem; align-items: center;
        }

        /* ── Error message ────────────────────────── */
        .pw-error-msg {
            font-size: .8rem; color: #dc2626;
            background: #fee2e2; border: 1px solid #fecaca;
            border-radius: 7px; padding: .4rem .65rem;
            display: flex; align-items: center; gap: .35rem;
            i { flex-shrink: 0; }
        }

        /* ── Actions ──────────────────────────────── */
        .pp-actions { display: flex; flex-direction: column; gap: .35rem; }
        .pp-action-btn {
            display: flex; align-items: center; gap: .6rem;
            width: 100%; padding: .6rem .75rem; border-radius: 8px;
            border: none; background: transparent;
            font-size: .8125rem; font-weight: 500; cursor: pointer;
            transition: background .15s, color .15s;
            color: #ef4444;
        }
        .pp-action-btn:hover { background: #fee2e2; }
        .pp-action-btn i { font-size: .9rem; width: 1rem; text-align: center; }

        /* ── Error panel ──────────────────────────── */
        .pp-error {
            padding: 2.5rem 1.5rem; text-align: center; color: var(--text-color-secondary);
            i { font-size: 2rem; opacity: .3; display: block; margin-bottom: .5rem; }
            p { font-size: .875rem; margin: 0 0 .75rem; }
        }
        .pp-retry-btn {
            background: transparent; border: 1px solid var(--surface-border);
            color: var(--p-primary-color); padding: .3rem .75rem;
            border-radius: 6px; font-size: .8rem; cursor: pointer;
        }
        .pp-retry-btn:hover { background: var(--surface-hover); }
    `]
})
export class AppProfilePanel {
    layoutService = inject(LayoutService);
    private userSvc  = inject(UserService);
    private authSvc  = inject(AuthService);
    private router   = inject(Router);
    private toast    = inject(ToastService);
    private http     = inject(HttpClient);
    private base     = environment.apiBaseUrl;

    profile  = signal<UserProfileDto | null>(null);
    loading  = signal(false);
    error    = signal(false);

    // ── Change password state ─────────────────────────────────────────────
    pwVisible = false;
    pwTab: PwTab    = 'current';
    otpStep: OtpStep = 'send';

    pwLoading = signal(false);
    pwError   = signal('');

    // Tab 1 model
    cp = { current: '', newPw: '', confirm: '' };
    // Tab 2 model
    otp = { code: '', newPw: '', confirm: '' };

    constructor() {
        effect(() => {
            const visible = this.layoutService.layoutState().profilePanelVisible;
            if (visible && !this.profile() && !this.loading()) {
                this.loadProfile();
            }
        });
    }

    close(): void {
        this.layoutService.closeProfilePanel();
    }

    loadProfile(): void {
        this.loading.set(true);
        this.error.set(false);
        this.userSvc.getMyProfile().subscribe({
            next: res => {
                if (res.success) this.profile.set(res.data);
                else             this.error.set(true);
                this.loading.set(false);
            },
            error: () => { this.error.set(true); this.loading.set(false); }
        });
    }

    switchTab(tab: PwTab): void {
        this.pwTab = tab;
        this.pwError.set('');
        this.otpStep = 'send';
        this.cp  = { current: '', newPw: '', confirm: '' };
        this.otp = { code: '', newPw: '', confirm: '' };
    }

    // ── Tab 1: change by current password ────────────────────────────────

    async changeByCurrentPassword(): Promise<void> {
        this.pwError.set('');
        if (!this.cp.current) { this.pwError.set('Current password is required.'); return; }
        if (!this.cp.newPw)   { this.pwError.set('New password is required.'); return; }
        if (this.cp.newPw !== this.cp.confirm) { this.pwError.set('Passwords do not match.'); return; }

        this.pwLoading.set(true);
        try {
            const res = await firstValueFrom(
                this.http.post<ApiResponse<boolean>>(
                    `${this.base}${API.AUTH.CHANGE_PASSWORD}`,
                    { currentPassword: this.cp.current, newPassword: this.cp.newPw }
                )
            );
            if (res.success) {
                this.toast.success('Password updated successfully!');
                this.pwVisible = false;
                this.cp = { current: '', newPw: '', confirm: '' };
            } else {
                this.pwError.set(res.message ?? 'Password change failed.');
            }
        } catch (e: any) {
            this.pwError.set(e?.error?.message ?? 'Password change failed. Please check your current password.');
        } finally {
            this.pwLoading.set(false);
        }
    }

    // ── Tab 2: send OTP ───────────────────────────────────────────────────

    async sendOtp(): Promise<void> {
        this.pwError.set('');
        this.pwLoading.set(true);
        try {
            const res = await firstValueFrom(
                this.http.post<ApiResponse<boolean>>(
                    `${this.base}${API.AUTH.SEND_PASSWORD_OTP}`, {}
                )
            );
            if (res.success) {
                this.otpStep = 'verify';
                this.otp.code = '';
                this.toast.info('OTP sent to your email address.');
            } else {
                this.pwError.set(res.message ?? 'Failed to send OTP.');
            }
        } catch (e: any) {
            this.pwError.set(e?.error?.message ?? 'Failed to send OTP. Please try again.');
        } finally {
            this.pwLoading.set(false);
        }
    }

    // ── Tab 2: verify OTP + change password ──────────────────────────────

    async changeByOtp(): Promise<void> {
        this.pwError.set('');
        if (!this.otp.code)    { this.pwError.set('Please enter the OTP code.'); return; }
        if (!this.otp.newPw)   { this.pwError.set('New password is required.'); return; }
        if (this.otp.newPw !== this.otp.confirm) { this.pwError.set('Passwords do not match.'); return; }

        this.pwLoading.set(true);
        try {
            const res = await firstValueFrom(
                this.http.post<ApiResponse<boolean>>(
                    `${this.base}${API.AUTH.CHANGE_PASSWORD_OTP}`,
                    { otpCode: this.otp.code, newPassword: this.otp.newPw }
                )
            );
            if (res.success) {
                this.toast.success('Password updated successfully!');
                this.pwVisible  = false;
                this.otpStep    = 'send';
                this.otp = { code: '', newPw: '', confirm: '' };
            } else {
                this.pwError.set(res.message ?? 'Invalid OTP or password change failed.');
            }
        } catch (e: any) {
            this.pwError.set(e?.error?.message ?? 'Invalid OTP or the code has expired.');
        } finally {
            this.pwLoading.set(false);
        }
    }

    logout(): void {
        this.layoutService.closeProfilePanel();
        this.authSvc.logout();
    }

    initials(p: UserProfileDto): string {
        const f = p.firstName?.[0] ?? '';
        const l = p.lastName?.[0] ?? '';
        return (f + l).toUpperCase() || p.username[0].toUpperCase();
    }

    avatarColor(p: UserProfileDto): string {
        const colors = [
            '#6366f1','#8b5cf6','#ec4899','#f43f5e',
            '#f97316','#eab308','#22c55e','#14b8a6','#3b82f6','#06b6d4'
        ];
        let hash = 0;
        for (const ch of p.username) hash = ch.charCodeAt(0) + ((hash << 5) - hash);
        return colors[Math.abs(hash) % colors.length];
    }
}
