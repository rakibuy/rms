import { Component, inject, signal, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, RouterModule } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { MessageModule } from 'primeng/message';
import { AppFloatingConfigurator } from '@/app/layout/component/app.floatingconfigurator';
import { AuthApiService } from '../services/auth-api.service';
import { ToastService } from '@/app/core/services/toast.service';

@Component({
    selector: 'app-confirm-email',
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
                            <i [class]="iconClass()" style="font-size:3rem;display:block" class="mb-4"></i>
                            <div class="text-surface-900 dark:text-surface-0 text-2xl font-bold mb-2">
                                {{ statusTitle() }}
                            </div>
                            <span class="text-muted-color text-sm">{{ statusSubtitle() }}</span>
                        </div>

                        @if (checking()) {
                            <div class="flex justify-center py-6">
                                <i class="pi pi-spin pi-spinner text-primary" style="font-size:2rem"></i>
                            </div>
                        }

                        @if (!checking() && confirmed()) {
                            <p-message severity="success"
                                       text="Your email address has been verified successfully!"
                                       styleClass="w-full mb-4" />
                            <a routerLink="/auth/login">
                                <p-button label="Continue to Login" icon="pi pi-sign-in" styleClass="w-full" />
                            </a>
                        }

                        @if (!checking() && !confirmed() && !noToken()) {
                            <p-message severity="error"
                                       [text]="errorMsg() || 'Verification failed. The link may have expired.'"
                                       styleClass="w-full mb-4" />

                            <div class="mt-6">
                                <div class="text-sm text-muted-color text-center mb-3">Didn't receive the link?</div>
                                <form [formGroup]="resendForm" (ngSubmit)="resend()">
                                    <div class="flex flex-col gap-3">
                                        <input pInputText formControlName="email" type="email"
                                               placeholder="Enter your email address" class="w-full" />
                                        @if (resendForm.get('email')?.invalid && resendForm.get('email')?.touched) {
                                            <small class="text-red-500 text-xs">Valid email required.</small>
                                        }
                                        <p-button type="submit" label="Resend Confirmation Email"
                                                  icon="pi pi-refresh" styleClass="w-full"
                                                  severity="secondary" [loading]="resending()" />
                                    </div>
                                </form>
                                @if (resendDone()) {
                                    <p-message severity="success" text="Confirmation email resent! Check your inbox."
                                               styleClass="w-full mt-3" />
                                }
                            </div>
                        }

                        @if (noToken()) {
                            <p-message severity="warn" text="No confirmation token found in the URL." styleClass="w-full mb-4" />
                            <div class="mt-4">
                                <div class="text-sm text-muted-color text-center mb-3">Enter your email to resend:</div>
                                <form [formGroup]="resendForm" (ngSubmit)="resend()">
                                    <div class="flex flex-col gap-3">
                                        <input pInputText formControlName="email" type="email"
                                               placeholder="your@email.com" class="w-full" />
                                        <p-button type="submit" label="Send Confirmation Email"
                                                  icon="pi pi-send" styleClass="w-full"
                                                  [loading]="resending()" />
                                    </div>
                                </form>
                                @if (resendDone()) {
                                    <p-message severity="success" text="Email sent! Check your inbox."
                                               styleClass="w-full mt-3" />
                                }
                            </div>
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
export class ConfirmEmailComponent implements OnInit {
    private authApi = inject(AuthApiService);
    private route   = inject(ActivatedRoute);
    private fb      = inject(FormBuilder);
    private toast   = inject(ToastService);

    checking   = signal(false);
    confirmed  = signal(false);
    noToken    = signal(false);
    errorMsg   = signal<string | null>(null);
    resending  = signal(false);
    resendDone = signal(false);

    resendForm = this.fb.group({
        email: ['', [Validators.required, Validators.email]]
    });

    statusTitle    = () => this.checking() ? 'Verifying...'
                         : this.confirmed()  ? 'Email Confirmed!'
                         : 'Verification Failed';
    statusSubtitle = () => this.checking() ? 'Please wait while we verify your email.'
                         : this.confirmed()  ? 'Your email has been successfully verified.'
                         : 'We could not verify your email address.';
    iconClass      = () => this.confirmed()
                         ? 'pi pi-check-circle text-green-500'
                         : 'pi pi-envelope text-primary';

    ngOnInit(): void {
        const token = this.route.snapshot.queryParamMap.get('token');
        if (!token) {
            this.noToken.set(true);
            return;
        }
        this.checking.set(true);
        this.authApi.confirmEmail(token).subscribe({
            next: res => {
                this.confirmed.set(res.success);
                if (!res.success) this.errorMsg.set(res.message);
                this.checking.set(false);
            },
            error: err => {
                this.errorMsg.set(err?.error?.message ?? 'Verification failed.');
                this.checking.set(false);
            }
        });
    }

    resend(): void {
        if (this.resendForm.invalid) { this.resendForm.markAllAsTouched(); return; }
        this.resending.set(true);
        this.authApi.resendConfirmation({ email: this.resendForm.value.email! }).subscribe({
            next: () => { this.resendDone.set(true); this.resending.set(false); },
            error: err => {
                this.toast.error(err?.error?.message ?? 'Failed to resend.');
                this.resending.set(false);
            }
        });
    }
}
