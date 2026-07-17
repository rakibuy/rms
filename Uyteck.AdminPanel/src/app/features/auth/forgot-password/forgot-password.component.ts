// ============================================================
// forgot-password.component.ts
// ============================================================
import { Component, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { MessageModule } from 'primeng/message';
import { AppFloatingConfigurator } from '@/app/layout/component/app.floatingconfigurator';
import { AuthApiService } from '../services/auth-api.service';
import { ToastService } from '@/app/core/services/toast.service';

@Component({
    selector: 'app-forgot-password',
    standalone: true,
    imports: [
        CommonModule, ReactiveFormsModule, RouterModule,
        ButtonModule, InputTextModule, MessageModule, AppFloatingConfigurator
    ],
    template: `
        <app-floating-configurator />
        <div class="bg-surface-50 dark:bg-surface-950 flex items-center justify-center min-h-screen min-w-screen overflow-hidden">
            <div class="flex flex-col items-center justify-center w-full px-4">
                <div style="border-radius:56px;padding:0.3rem;background:linear-gradient(180deg,var(--primary-color) 10%,rgba(33,150,243,0) 30%)"
                     class="w-full max-w-[480px]">
                    <div class="w-full bg-surface-0 dark:bg-surface-900 py-14 px-8 sm:px-12" style="border-radius:53px">
                        <div class="text-center mb-8">
                            <i class="pi pi-lock text-primary mb-4" style="font-size:3rem;display:block"></i>
                            <div class="text-surface-900 dark:text-surface-0 text-2xl font-bold mb-2">Forgot Password?</div>
                            <span class="text-muted-color text-sm">Enter your email and we'll send reset instructions.</span>
                        </div>

                        @if (sent()) {
                            <p-message severity="success" text="Reset link sent! Please check your inbox." styleClass="w-full mb-4" />
                        }
                        @if (errorMsg()) {
                            <p-message severity="error" [text]="errorMsg()!" styleClass="w-full mb-4" />
                        }

                        @if (!sent()) {
                            <form [formGroup]="form" (ngSubmit)="onSubmit()">
                                <div class="flex flex-col gap-5">
                                    <div>
                                        <label for="email" class="block font-semibold mb-2">Email Address</label>
                                        <input pInputText id="email" formControlName="email"
                                               placeholder="Enter your email" class="w-full"
                                               type="email" />
                                        @if (form.get('email')?.invalid && form.get('email')?.touched) {
                                            <small class="text-red-500 text-xs">Valid email is required.</small>
                                        }
                                    </div>
                                    <p-button type="submit" label="Send Reset Link" icon="pi pi-send"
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
export class ForgotPasswordComponent {
    private fb      = inject(FormBuilder);
    private authApi = inject(AuthApiService);
    private toast   = inject(ToastService);

    loading  = signal(false);
    sent     = signal(false);
    errorMsg = signal<string | null>(null);

    form = this.fb.group({
        email: ['', [Validators.required, Validators.email]]
    });

    onSubmit(): void {
        if (this.form.invalid) { this.form.markAllAsTouched(); return; }
        this.loading.set(true);
        this.errorMsg.set(null);
        this.authApi.forgotPassword({ email: this.form.value.email! }).subscribe({
            next: res => {
                if (res.success) { this.sent.set(true); }
                else { this.errorMsg.set(res.message); }
                this.loading.set(false);
            },
            error: err => {
                this.errorMsg.set(err?.error?.message ?? 'Request failed.');
                this.loading.set(false);
            }
        });
    }
}
