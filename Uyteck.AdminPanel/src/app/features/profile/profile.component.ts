// ============================================================
// profile.component.ts  — Full editable user profile page
// Covers:
//   • Basic info edit (name, phone, timezone, language, country)
//   • Avatar URL update
//   • 2FA enable / disable with QR code
//   • Email confirmation status + resend
// ============================================================
import { Component, inject, signal, OnInit, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { PasswordModule } from 'primeng/password';
import { MessageModule } from 'primeng/message';
import { TagModule } from 'primeng/tag';
import { DividerModule } from 'primeng/divider';
import { UserService } from '@/app/features/users/services/user.service';
import { AuthApiService } from '@/app/features/auth/services/auth-api.service';
import { ToastService } from '@/app/core/services/toast.service';
import { UserProfileDto } from '@/app/features/users/models/user.models';

const TIMEZONES = [
    'UTC', 'Asia/Dhaka', 'Asia/Kolkata', 'Asia/Dubai', 'Asia/Singapore',
    'Asia/Tokyo', 'Europe/London', 'Europe/Berlin', 'America/New_York',
    'America/Los_Angeles', 'Australia/Sydney'
];

@Component({
    selector: 'app-profile',
    standalone: true,
    imports: [
        CommonModule, FormsModule, ReactiveFormsModule, RouterModule,
        ButtonModule, InputTextModule, PasswordModule, MessageModule,
        TagModule, DividerModule
    ],
    template: `
    <div class="card mx-auto" style="max-width:860px">

        <!-- ── Header ── -->
        <div class="flex items-center gap-4 mb-6">
            <div class="profile-avatar" [style.background]="avatarBg()">
                {{ initials() }}
            </div>
            <div>
                <h2 class="text-2xl font-bold m-0">{{ profile()?.fullName || profile()?.username }}</h2>
                <p class="text-muted-color text-sm m-0">&#64;{{ profile()?.username }}</p>
                <div class="flex gap-2 mt-1 flex-wrap">
                    @for (role of profile()?.roles ?? []; track role) {
                        <p-tag [value]="role" severity="secondary" />
                    }
                </div>
            </div>
        </div>

        @if (pageLoading()) {
            <div class="flex justify-center py-10">
                <i class="pi pi-spin pi-spinner text-primary" style="font-size:2rem"></i>
            </div>
        }

        @if (!pageLoading() && profile()) {

        <!-- ══════════════════════════════════════════════════ -->
        <!-- SECTION 1: Basic Info                             -->
        <!-- ══════════════════════════════════════════════════ -->
        <div class="profile-section">
            <div class="profile-section-title">
                <i class="pi pi-user"></i> Basic Information
            </div>

            <form [formGroup]="infoForm" (ngSubmit)="saveBasicInfo()">
                <div class="grid grid-cols-1 md:grid-cols-2 gap-4">

                    <div class="field">
                        <label class="field-label">First Name</label>
                        <input pInputText formControlName="firstName" placeholder="First name" class="w-full" />
                    </div>

                    <div class="field">
                        <label class="field-label">Last Name</label>
                        <input pInputText formControlName="lastName" placeholder="Last name" class="w-full" />
                    </div>

                    <div class="field">
                        <label class="field-label">Phone Number</label>
                        <input pInputText formControlName="phoneNumber" placeholder="+8801XXXXXXXXX" class="w-full" />
                    </div>

                    <div class="field">
                        <label class="field-label">Timezone</label>
                        <select formControlName="timezone" class="w-full p-inputtext">
                            <option value="">Select timezone</option>
                            @for (tz of timezones; track tz) {
                                <option [value]="tz">{{ tz }}</option>
                            }
                        </select>
                    </div>

                    <div class="field">
                        <label class="field-label">Country Code</label>
                        <input pInputText formControlName="countryCode" placeholder="BD, US, GB..." maxlength="2" class="w-full" />
                    </div>

                    <div class="field">
                        <label class="field-label">Language Code</label>
                        <input pInputText formControlName="languageCode" placeholder="en, bn, fr..." maxlength="2" class="w-full" />
                    </div>

                    <div class="field md:col-span-2">
                        <label class="field-label">Avatar URL</label>
                        <input pInputText formControlName="avatarUrl" placeholder="https://..." class="w-full" />
                        <small class="text-muted-color">Direct URL to your profile image (HTTPS)</small>
                    </div>

                </div>

                @if (infoError()) {
                    <p-message severity="error" [text]="infoError()!" styleClass="w-full mt-3" />
                }

                <div class="flex justify-end mt-4">
                    <p-button type="submit" label="Save Changes" icon="pi pi-check"
                              [loading]="infoSaving()" [disabled]="infoSaving()" />
                </div>
            </form>
        </div>

        <p-divider />

        <!-- ══════════════════════════════════════════════════ -->
        <!-- SECTION 2: Email Verification                     -->
        <!-- ══════════════════════════════════════════════════ -->
        <div class="profile-section">
            <div class="profile-section-title">
                <i class="pi pi-envelope"></i> Email Verification
            </div>

            <div class="flex items-center justify-between flex-wrap gap-3">
                <div>
                    <div class="font-semibold">{{ profile()!.email }}</div>
                    <div class="text-sm text-muted-color mt-1">
                        @if (profile()!.isEmailConfirmed) {
                            <span class="text-green-500"><i class="pi pi-check-circle mr-1"></i>Verified</span>
                        } @else {
                            <span class="text-orange-500"><i class="pi pi-exclamation-triangle mr-1"></i>Not verified — check your inbox</span>
                        }
                    </div>
                </div>
                @if (!profile()!.isEmailConfirmed) {
                    <p-button label="Resend Verification Email" icon="pi pi-send"
                              severity="secondary" size="small"
                              [loading]="resendingEmail()" (onClick)="resendEmailConfirmation()" />
                }
            </div>
        </div>

        <p-divider />

        <!-- ══════════════════════════════════════════════════ -->
        <!-- SECTION 3: Two-Factor Authentication              -->
        <!-- ══════════════════════════════════════════════════ -->
        <div class="profile-section">
            <div class="profile-section-title">
                <i class="pi pi-shield"></i> Two-Factor Authentication (2FA)
            </div>

            @if (!twoFaEnabled()) {
                <!-- 2FA is OFF -->
                <div class="twofa-status twofa-off">
                    <i class="pi pi-lock-open"></i>
                    <div>
                        <div class="font-semibold">2FA is disabled</div>
                        <div class="text-sm text-muted-color">Add an extra layer of security to your account.</div>
                    </div>
                </div>

                @if (!setupData()) {
                    <p-button label="Enable Two-Factor Authentication" icon="pi pi-qrcode"
                              class="mt-4" [loading]="twoFaLoading()" (onClick)="startSetup()" />
                }

                @if (setupData()) {
                    <div class="twofa-setup-card mt-4">
                        <p class="text-sm mb-3">
                            <strong>Step 1:</strong> Scan this QR code with
                            <strong>Google Authenticator</strong>, <strong>Authy</strong>, or any TOTP app.
                        </p>

                        <!-- QR Code rendered as image via Google Charts API (no external lib needed) -->
                        <div class="flex justify-center mb-4">
                            <img [src]="qrImageUrl()" alt="2FA QR Code"
                                 width="200" height="200"
                                 class="border rounded-lg p-2 bg-white" />
                        </div>

                        <div class="twofa-secret-box">
                            <span class="text-xs text-muted-color block mb-1">Or enter this secret manually:</span>
                            <code class="text-sm font-mono">{{ setupData()!.secret }}</code>
                        </div>

                        <p class="text-sm mt-4 mb-2">
                            <strong>Step 2:</strong> Enter the 6-digit code from your app to confirm:
                        </p>

                        <div class="flex gap-3">
                            <input pInputText [(ngModel)]="confirmCode" placeholder="000000"
                                   maxlength="6" class="text-center text-xl tracking-widest flex-1"
                                   (keyup.enter)="confirmEnable()" autocomplete="one-time-code" />
                            <p-button label="Verify & Enable" icon="pi pi-check"
                                      [loading]="twoFaLoading()"
                                      [disabled]="confirmCode.length !== 6 || twoFaLoading()"
                                      (onClick)="confirmEnable()" />
                        </div>

                        @if (twoFaError()) {
                            <p-message severity="error" [text]="twoFaError()!" styleClass="w-full mt-3" />
                        }

                        <p-button label="Cancel" severity="secondary" size="small" [outlined]="true"
                                  class="mt-3" (onClick)="cancelSetup()" />
                    </div>
                }

            } @else {
                <!-- 2FA is ON -->
                <div class="twofa-status twofa-on">
                    <i class="pi pi-shield"></i>
                    <div>
                        <div class="font-semibold">2FA is enabled</div>
                        <div class="text-sm text-muted-color">Your account is protected with TOTP authentication.</div>
                    </div>
                </div>

                @if (!showDisableForm()) {
                    <p-button label="Disable 2FA" icon="pi pi-lock-open"
                              severity="danger" [outlined]="true" size="small"
                              class="mt-4" (onClick)="showDisableForm.set(true)" />
                } @else {
                    <div class="twofa-setup-card mt-4">
                        <p class="text-sm mb-3 text-orange-600">
                            <i class="pi pi-exclamation-triangle mr-1"></i>
                            Disabling 2FA will make your account less secure. Enter your current password to confirm.
                        </p>
                        <div class="flex gap-3">
                            <input pInputText type="password" [(ngModel)]="disablePassword"
                                   placeholder="Current password" class="flex-1"
                                   (keyup.enter)="confirmDisable()" />
                            <p-button label="Disable" icon="pi pi-times"
                                      severity="danger"
                                      [loading]="twoFaLoading()"
                                      [disabled]="!disablePassword || twoFaLoading()"
                                      (onClick)="confirmDisable()" />
                        </div>
                        @if (twoFaError()) {
                            <p-message severity="error" [text]="twoFaError()!" styleClass="w-full mt-3" />
                        }
                        <p-button label="Cancel" severity="secondary" size="small" [outlined]="true"
                                  class="mt-3" (onClick)="showDisableForm.set(false); twoFaError.set('')" />
                    </div>
                }
            }
        </div>

        <p-divider />

        <!-- ══════════════════════════════════════════════════ -->
        <!-- SECTION 4: Account Info (read-only)               -->
        <!-- ══════════════════════════════════════════════════ -->
        <div class="profile-section">
            <div class="profile-section-title">
                <i class="pi pi-info-circle"></i> Account Information
            </div>
            <div class="grid grid-cols-1 md:grid-cols-2 gap-4 text-sm">
                <div class="info-row">
                    <span class="info-label">User ID</span>
                    <span class="info-value">#{{ profile()!.id }}</span>
                </div>
                <div class="info-row">
                    <span class="info-label">Status</span>
                    <span [class]="profile()!.isActive ? 'text-green-500 font-semibold' : 'text-red-500 font-semibold'">
                        {{ profile()!.isActive ? 'Active' : 'Inactive' }}
                    </span>
                </div>
                <div class="info-row">
                    <span class="info-label">Member Since</span>
                    <span class="info-value">{{ profile()!.createdAt | date:'dd MMM yyyy' }}</span>
                </div>
                <div class="info-row">
                    <span class="info-label">Last Login</span>
                    <span class="info-value">{{ (profile()!.lastLoginAt | date:'dd MMM yyyy, HH:mm') || '—' }}</span>
                </div>
                <div class="info-row">
                    <span class="info-label">Auth Provider</span>
                    <span class="info-value">{{ profile()!.isGoogleUser ? 'Google OAuth' : 'Password' }}</span>
                </div>
            </div>
        </div>

        } <!-- end !pageLoading -->

    </div>
    `,
    styles: [`
        .card { background: var(--surface-card); border-radius: 12px; padding: 2rem; box-shadow: 0 1px 6px rgba(0,0,0,.08); }

        .profile-avatar {
            width: 4.5rem; height: 4.5rem; border-radius: 50%; flex-shrink: 0;
            display: flex; align-items: center; justify-content: center;
            color: #fff; font-size: 1.5rem; font-weight: 700;
            box-shadow: 0 2px 8px rgba(0,0,0,.15);
        }

        .profile-section { margin-bottom: 1.5rem; }
        .profile-section-title {
            font-size: .75rem; font-weight: 700; text-transform: uppercase;
            letter-spacing: .07em; color: var(--text-color-secondary);
            display: flex; align-items: center; gap: .4rem;
            margin-bottom: 1rem;
            i { font-size: .8rem; }
        }

        .field { display: flex; flex-direction: column; gap: .35rem; }
        .field-label { font-size: .7rem; font-weight: 600; text-transform: uppercase; letter-spacing: .04em; color: var(--text-color-secondary); }
        select.p-inputtext { appearance: auto; cursor: pointer; }

        .twofa-status {
            display: flex; align-items: center; gap: .85rem;
            padding: .875rem 1rem; border-radius: 10px;
            i { font-size: 1.5rem; }
        }
        .twofa-on  { background: #dcfce7; color: #15803d; border: 1px solid #bbf7d0; }
        .twofa-off { background: var(--surface-ground); color: var(--text-color-secondary); border: 1px solid var(--surface-border); }

        .twofa-setup-card {
            background: var(--surface-ground); border: 1px solid var(--surface-border);
            border-radius: 10px; padding: 1.25rem;
        }
        .twofa-secret-box {
            background: var(--surface-card); border: 1px dashed var(--surface-border);
            border-radius: 8px; padding: .6rem 1rem; text-align: center;
            code { font-size: .875rem; letter-spacing: .1em; color: var(--p-primary-color); }
        }

        .info-row { display: flex; flex-direction: column; gap: .15rem; }
        .info-label { font-size: .7rem; font-weight: 600; text-transform: uppercase; letter-spacing: .05em; color: var(--text-color-secondary); }
        .info-value { font-size: .875rem; color: var(--text-color); }
    `]
})
export class ProfileComponent implements OnInit {
    private userSvc  = inject(UserService);
    private authApi  = inject(AuthApiService);
    private toast    = inject(ToastService);
    private fb       = inject(FormBuilder);

    // ── State ────────────────────────────────────────────────────────────────
    profile      = signal<UserProfileDto | null>(null);
    pageLoading  = signal(false);

    // Basic info form
    infoSaving = signal(false);
    infoError  = signal('');

    // Email resend
    resendingEmail = signal(false);

    // 2FA
    twoFaEnabled    = signal(false);
    twoFaLoading    = signal(false);
    twoFaError      = signal('');
    setupData       = signal<{ secret: string; qrCodeUri: string } | null>(null);
    showDisableForm = signal(false);
    confirmCode     = '';
    disablePassword = '';

    timezones = TIMEZONES;

    infoForm = this.fb.group({
        firstName:   [''],
        lastName:    [''],
        phoneNumber: [''],
        timezone:    [''],
        countryCode: ['', [Validators.maxLength(2)]],
        languageCode:['', [Validators.maxLength(2)]],
        avatarUrl:   ['']
    });

    // ── QR image via Google Charts (no external library) ─────────────────────
    qrImageUrl = computed(() => {
        const d = this.setupData();
        if (!d) return '';
        const encoded = encodeURIComponent(d.qrCodeUri);
        return `https://chart.googleapis.com/chart?chs=200x200&chld=M|0&cht=qr&chl=${encoded}`;
    });

    // ── Initials + color ─────────────────────────────────────────────────────
    initials = computed(() => {
        const p = this.profile();
        if (!p) return '';
        return ((p.firstName?.[0] ?? '') + (p.lastName?.[0] ?? '')).toUpperCase()
            || p.username[0].toUpperCase();
    });

    avatarBg = computed(() => {
        const p = this.profile();
        if (!p) return '#6366f1';
        const colors = ['#6366f1','#8b5cf6','#ec4899','#f43f5e','#f97316','#22c55e','#14b8a6','#3b82f6'];
        let hash = 0;
        for (const ch of p.username) hash = ch.charCodeAt(0) + ((hash << 5) - hash);
        return colors[Math.abs(hash) % colors.length];
    });

    // ── Init ─────────────────────────────────────────────────────────────────
    ngOnInit(): void {
        this.loadProfile();
    }

    loadProfile(): void {
        this.pageLoading.set(true);
        this.userSvc.getMyProfile().subscribe({
            next: res => {
                if (res.success) {
                    this.profile.set(res.data);
                    this.twoFaEnabled.set(res.data.isTwoFactorEnabled);
                    this.infoForm.patchValue({
                        firstName:   res.data.firstName   ?? '',
                        lastName:    res.data.lastName    ?? '',
                        phoneNumber: res.data.phoneNumber ?? '',
                        timezone:    res.data.timezone    ?? '',
                        countryCode: res.data.countryCode ?? '',
                        languageCode:res.data.languageCode?? '',
                        avatarUrl:   res.data.avatarUrl   ?? ''
                    });
                }
                this.pageLoading.set(false);
            },
            error: () => { this.pageLoading.set(false); }
        });
    }

    // ── Basic Info Save ───────────────────────────────────────────────────────
    saveBasicInfo(): void {
        if (this.infoForm.invalid) return;
        this.infoSaving.set(true);
        this.infoError.set('');

        const v = this.infoForm.value;
        this.userSvc.updateMyProfile({
            firstName:   v.firstName   || undefined,
            lastName:    v.lastName    || undefined,
            phoneNumber: v.phoneNumber || undefined,
            timezone:    v.timezone    || undefined,
            countryCode: v.countryCode || undefined,
            languageCode:v.languageCode|| undefined,
            avatarUrl:   v.avatarUrl   || undefined
        }).subscribe({
            next: res => {
                if (res.success) {
                    this.toast.success('Profile updated successfully!');
                    this.loadProfile();
                } else {
                    this.infoError.set(res.message ?? 'Failed to save.');
                }
                this.infoSaving.set(false);
            },
            error: err => {
                this.infoError.set(err?.error?.message ?? 'Failed to save profile.');
                this.infoSaving.set(false);
            }
        });
    }

    // ── Email Verification ────────────────────────────────────────────────────
    resendEmailConfirmation(): void {
        const email = this.profile()?.email;
        if (!email) return;
        this.resendingEmail.set(true);
        this.authApi.resendConfirmation({ email }).subscribe({
            next: () => {
                this.toast.success('Confirmation email sent! Check your inbox.');
                this.resendingEmail.set(false);
            },
            error: err => {
                this.toast.error(err?.error?.message ?? 'Failed to resend email.');
                this.resendingEmail.set(false);
            }
        });
    }

    // ── 2FA Setup ─────────────────────────────────────────────────────────────
    startSetup(): void {
        this.twoFaLoading.set(true);
        this.twoFaError.set('');
        this.authApi.get2FASetup().subscribe({
            next: res => {
                if (res.success) this.setupData.set(res.data);
                else             this.twoFaError.set(res.message ?? 'Setup failed.');
                this.twoFaLoading.set(false);
            },
            error: err => {
                this.twoFaError.set(err?.error?.message ?? 'Setup failed.');
                this.twoFaLoading.set(false);
            }
        });
    }

    cancelSetup(): void {
        this.setupData.set(null);
        this.confirmCode = '';
        this.twoFaError.set('');
    }

    confirmEnable(): void {
        if (this.confirmCode.length !== 6) return;
        this.twoFaLoading.set(true);
        this.twoFaError.set('');
        this.authApi.enable2FA({ code: this.confirmCode }).subscribe({
            next: res => {
                if (res.success) {
                    this.twoFaEnabled.set(true);
                    this.setupData.set(null);
                    this.confirmCode = '';
                    this.toast.success('Two-factor authentication enabled!');
                    this.loadProfile();
                } else {
                    this.twoFaError.set(res.message ?? 'Invalid code.');
                }
                this.twoFaLoading.set(false);
            },
            error: err => {
                this.twoFaError.set(err?.error?.message ?? 'Invalid code. Try again.');
                this.twoFaLoading.set(false);
            }
        });
    }

    confirmDisable(): void {
        if (!this.disablePassword) return;
        this.twoFaLoading.set(true);
        this.twoFaError.set('');
        this.authApi.disable2FA({ password: this.disablePassword }).subscribe({
            next: res => {
                if (res.success) {
                    this.twoFaEnabled.set(false);
                    this.showDisableForm.set(false);
                    this.disablePassword = '';
                    this.toast.success('Two-factor authentication disabled.');
                    this.loadProfile();
                } else {
                    this.twoFaError.set(res.message ?? 'Failed to disable 2FA.');
                }
                this.twoFaLoading.set(false);
            },
            error: err => {
                this.twoFaError.set(err?.error?.message ?? 'Incorrect password.');
                this.twoFaLoading.set(false);
            }
        });
    }
}
