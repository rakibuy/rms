import { Component, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators, AbstractControl, ValidationErrors } from '@angular/forms';
import { Router, RouterModule } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { PasswordModule } from 'primeng/password';
import { MessageModule } from 'primeng/message';
import { AppFloatingConfigurator } from '@/app/layout/component/app.floatingconfigurator';
import { AuthApiService } from '../services/auth-api.service';
import { AuthService } from '@/app/core/services/auth.service';
import { ToastService } from '@/app/core/services/toast.service';

function passwordMatchValidator(control: AbstractControl): ValidationErrors | null {
    const pw = control.get('newPassword')?.value;
    const cf = control.get('confirmPassword')?.value;
    return pw && cf && pw !== cf ? { passwordMismatch: true } : null;
}

@Component({
    selector: 'app-change-password',
    standalone: true,
    imports: [
        CommonModule, ReactiveFormsModule, RouterModule,
        ButtonModule, PasswordModule, MessageModule, AppFloatingConfigurator
    ],
    template: `
        <app-floating-configurator />
        <div class="bg-surface-50 dark:bg-surface-950 flex items-center justify-center min-h-screen min-w-screen overflow-hidden">
            <div class="flex flex-col items-center justify-center w-full px-4">
                <div style="border-radius:56px;padding:0.3rem;background:linear-gradient(180deg,var(--primary-color) 10%,rgba(33,150,243,0) 30%)"
                     class="w-full max-w-[480px]">
                    <div class="w-full bg-surface-0 dark:bg-surface-900 py-14 px-8 sm:px-12" style="border-radius:53px">

                        <div class="text-center mb-8">
                            <i class="pi pi-shield text-primary mb-4" style="font-size:3rem;display:block"></i>
                            <div class="text-surface-900 dark:text-surface-0 text-2xl font-bold mb-2">Change Required</div>
                            <span class="text-muted-color text-sm">Your account requires a password change before continuing.</span>
                        </div>

                        @if (errorMsg()) {
                            <p-message severity="error" [text]="errorMsg()!" styleClass="w-full mb-4" />
                        }

                        <form [formGroup]="form" (ngSubmit)="onSubmit()">
                            <div class="flex flex-col gap-5">
                                <div>
                                    <label for="currentPassword" class="block font-semibold mb-2">Current Password</label>
                                    <p-password id="currentPassword" formControlName="currentPassword"
                                                placeholder="Enter current password"
                                                [toggleMask]="true" [feedback]="false"
                                                styleClass="w-full" [fluid]="true" />
                                    @if (form.get('currentPassword')?.invalid && form.get('currentPassword')?.touched) {
                                        <small class="text-red-500 text-xs">Current password is required.</small>
                                    }
                                </div>
                                <div>
                                    <label for="newPassword" class="block font-semibold mb-2">New Password</label>
                                    <p-password id="newPassword" formControlName="newPassword"
                                                placeholder="Minimum 8 characters"
                                                [toggleMask]="true" [feedback]="true"
                                                styleClass="w-full" [fluid]="true" />
                                    @if (form.get('newPassword')?.invalid && form.get('newPassword')?.touched) {
                                        <small class="text-red-500 text-xs">Password must be at least 8 characters.</small>
                                    }
                                </div>
                                <div>
                                    <label for="confirmPassword" class="block font-semibold mb-2">Confirm New Password</label>
                                    <p-password id="confirmPassword" formControlName="confirmPassword"
                                                placeholder="Confirm new password"
                                                [toggleMask]="true" [feedback]="false"
                                                styleClass="w-full" [fluid]="true" />
                                    @if (form.hasError('passwordMismatch') && form.get('confirmPassword')?.touched) {
                                        <small class="text-red-500 text-xs">Passwords do not match.</small>
                                    }
                                </div>
                                <p-button type="submit" label="Update Password & Continue"
                                          icon="pi pi-check" styleClass="w-full"
                                          [loading]="loading()" [disabled]="loading()" />
                            </div>
                        </form>

                        <div class="text-center mt-6">
                            <button class="text-sm text-muted-color hover:text-primary cursor-pointer" (click)="logout()">
                                <i class="pi pi-sign-out mr-1"></i> Logout instead
                            </button>
                        </div>

                    </div>
                </div>
            </div>
        </div>
    `
})
export class ChangePasswordComponent {
    private fb      = inject(FormBuilder);
    private authApi = inject(AuthApiService);
    private authSvc = inject(AuthService);
    private router  = inject(Router);
    private toast   = inject(ToastService);

    loading  = signal(false);
    errorMsg = signal<string | null>(null);

    form = this.fb.group({
        currentPassword: ['', [Validators.required]],
        newPassword:     ['', [Validators.required, Validators.minLength(8)]],
        confirmPassword: ['', [Validators.required]]
    }, { validators: passwordMatchValidator });

    onSubmit(): void {
        if (this.form.invalid) { this.form.markAllAsTouched(); return; }
        this.loading.set(true);
        this.errorMsg.set(null);

        this.authApi.changePassword({
            currentPassword: this.form.value.currentPassword!,
            newPassword:     this.form.value.newPassword!
        }).subscribe({
            next: res => {
                if (res.success) {
                    this.toast.success('Password changed! Please log in again.');
                    this.authSvc.logout();
                } else {
                    this.errorMsg.set(res.message ?? 'Failed to change password.');
                }
                this.loading.set(false);
            },
            error: err => {
                this.errorMsg.set(err?.error?.message ?? 'Incorrect current password.');
                this.loading.set(false);
            }
        });
    }

    logout(): void {
        this.authSvc.logout();
    }
}
