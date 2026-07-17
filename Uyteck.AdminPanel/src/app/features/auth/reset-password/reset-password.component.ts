import { Component, inject, signal, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators, AbstractControl, ValidationErrors } from '@angular/forms';
import { ActivatedRoute, RouterModule } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { PasswordModule } from 'primeng/password';
import { MessageModule } from 'primeng/message';
import { AppFloatingConfigurator } from '@/app/layout/component/app.floatingconfigurator';
import { AuthApiService } from '../services/auth-api.service';
import { ToastService } from '@/app/core/services/toast.service';

function passwordMatchValidator(control: AbstractControl): ValidationErrors | null {
    const pw = control.get('newPassword')?.value;
    const cf = control.get('confirmPassword')?.value;
    return pw && cf && pw !== cf ? { passwordMismatch: true } : null;
}

@Component({
    selector: 'app-reset-password',
    standalone: true,
    imports: [
        CommonModule, ReactiveFormsModule, RouterModule,
        ButtonModule, InputTextModule, PasswordModule, MessageModule, AppFloatingConfigurator
    ],
    template: `
        <app-floating-configurator />
        <div class="bg-surface-50 dark:bg-surface-950 flex items-center justify-center min-h-screen min-w-screen overflow-hidden">
            <div class="flex flex-col items-center justify-center w-full px-4">
                <div style="border-radius:56px;padding:0.3rem;background:linear-gradient(180deg,var(--primary-color) 10%,rgba(33,150,243,0) 30%)"
                     class="w-full max-w-[480px]">
                    <div class="w-full bg-surface-0 dark:bg-surface-900 py-14 px-8 sm:px-12" style="border-radius:53px">

                        <div class="text-center mb-8">
                            <i class="pi pi-key text-primary mb-4" style="font-size:3rem;display:block"></i>
                            <div class="text-surface-900 dark:text-surface-0 text-2xl font-bold mb-2">Set New Password</div>
                            <span class="text-muted-color text-sm">Enter and confirm your new password.</span>
                        </div>

                        @if (!token()) {
                            <p-message severity="error" text="Invalid reset link. Please request a new one." styleClass="w-full mb-4" />
                            <div class="text-center mt-4">
                                <a routerLink="/auth/forgot-password" class="text-sm text-primary font-medium hover:underline">
                                    Request new reset link
                                </a>
                            </div>
                        }

                        @if (done()) {
                            <p-message severity="success" text="Password reset successfully! You can now log in." styleClass="w-full mb-4" />
                            <div class="text-center mt-4">
                                <a routerLink="/auth/login" class="text-sm text-primary font-medium hover:underline">
                                    <i class="pi pi-sign-in mr-1"></i> Go to Login
                                </a>
                            </div>
                        }

                        @if (errorMsg()) {
                            <p-message severity="error" [text]="errorMsg()!" styleClass="w-full mb-4" />
                        }

                        @if (token() && !done()) {
                            <form [formGroup]="form" (ngSubmit)="onSubmit()">
                                <div class="flex flex-col gap-5">
                                    <div>
                                        <label for="newPassword" class="block font-semibold mb-2">New Password</label>
                                        <p-password id="newPassword" formControlName="newPassword"
                                                    placeholder="Enter new password"
                                                    [toggleMask]="true" [feedback]="true"
                                                    styleClass="w-full" [fluid]="true" />
                                        @if (form.get('newPassword')?.invalid && form.get('newPassword')?.touched) {
                                            <small class="text-red-500 text-xs">Password must be at least 8 characters.</small>
                                        }
                                    </div>
                                    <div>
                                        <label for="confirmPassword" class="block font-semibold mb-2">Confirm Password</label>
                                        <p-password id="confirmPassword" formControlName="confirmPassword"
                                                    placeholder="Confirm new password"
                                                    [toggleMask]="true" [feedback]="false"
                                                    styleClass="w-full" [fluid]="true" />
                                        @if (form.hasError('passwordMismatch') && form.get('confirmPassword')?.touched) {
                                            <small class="text-red-500 text-xs">Passwords do not match.</small>
                                        }
                                    </div>
                                    <p-button type="submit" label="Reset Password" icon="pi pi-check"
                                              styleClass="w-full" [loading]="loading()" />
                                </div>
                            </form>
                        }

                        <div class="text-center mt-6">
                            <a routerLink="/auth/login" class="text-sm text-primary font-medium hover:underline">
                                <i class="pi pi-arrow-left mr-1"></i> Back to Login
                            </a>
                        </div>
                    </div>
                </div>
            </div>
        </div>
    `
})
export class ResetPasswordComponent implements OnInit {
    private fb       = inject(FormBuilder);
    private authApi  = inject(AuthApiService);
    private route    = inject(ActivatedRoute);
    private toast    = inject(ToastService);

    loading  = signal(false);
    done     = signal(false);
    errorMsg = signal<string | null>(null);
    token    = signal<string | null>(null);

    form = this.fb.group({
        newPassword:     ['', [Validators.required, Validators.minLength(8)]],
        confirmPassword: ['', [Validators.required]]
    }, { validators: passwordMatchValidator });

    ngOnInit(): void {
        const t = this.route.snapshot.queryParamMap.get('token');
        this.token.set(t);
    }

    onSubmit(): void {
        if (this.form.invalid) { this.form.markAllAsTouched(); return; }
        const t = this.token();
        if (!t) return;

        this.loading.set(true);
        this.errorMsg.set(null);

        this.authApi.resetPassword({ token: t, newPassword: this.form.value.newPassword! }).subscribe({
            next: res => {
                if (res.success) {
                    this.done.set(true);
                    this.toast.success('Password reset successfully!');
                } else {
                    this.errorMsg.set(res.message ?? 'Reset failed.');
                }
                this.loading.set(false);
            },
            error: err => {
                this.errorMsg.set(err?.error?.message ?? 'Reset failed. The link may have expired.');
                this.loading.set(false);
            }
        });
    }
}
