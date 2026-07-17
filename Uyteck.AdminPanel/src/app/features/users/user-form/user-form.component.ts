import { Component, inject, input, output, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { CheckboxModule } from 'primeng/checkbox';
import { UserService } from '../services/user.service';
import { UserDto, CreateUserDto, UpdateUserDto } from '../models/user.models';
import { ToastService } from '@/app/core/services/toast.service';

@Component({
    selector: 'app-user-form',
    standalone: true,
    imports: [CommonModule, ReactiveFormsModule, ButtonModule, InputTextModule, CheckboxModule],
    template: `
        <form [formGroup]="form" (ngSubmit)="onSubmit()" class="flex flex-col gap-4 pt-2">

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                    <label class="block text-sm font-medium mb-1">First Name *</label>
                    <input pInputText formControlName="firstName" class="w-full" placeholder="First name" />
                    @if (isInvalid('firstName')) {
                        <small class="text-red-500 text-xs">Required.</small>
                    }
                </div>
                <div>
                    <label class="block text-sm font-medium mb-1">Last Name *</label>
                    <input pInputText formControlName="lastName" class="w-full" placeholder="Last name" />
                    @if (isInvalid('lastName')) {
                        <small class="text-red-500 text-xs">Required.</small>
                    }
                </div>
            </div>

            <div>
                <label class="block text-sm font-medium mb-1">Email *</label>
                <input pInputText formControlName="email" type="email" class="w-full" placeholder="Email address" />
                @if (isInvalid('email')) {
                    <small class="text-red-500 text-xs">Valid email required.</small>
                }
            </div>

            @if (!user()) {
                <div>
                    <label class="block text-sm font-medium mb-1">Username *</label>
                    <input pInputText formControlName="username" class="w-full" placeholder="Username" />
                    @if (isInvalid('username')) {
                        <small class="text-red-500 text-xs">Required.</small>
                    }
                </div>
                <div>
                    <label class="block text-sm font-medium mb-1">
                        Password
                        <span class="text-xs font-normal text-surface-400 ml-1">(default: User&#64;123)</span>
                    </label>
                    <input pInputText formControlName="password" type="text" class="w-full"
                           placeholder="Leave blank to use default password" />
                    <small class="text-surface-400 text-xs">
                        <i class="pi pi-info-circle mr-1"></i>
                        Default password <strong>User&#64;123</strong> is used if left blank.
                        The user should change it on first login.
                    </small>
                </div>
            }

            @if (user()) {
                <div class="flex items-center gap-2">
                    <p-checkbox formControlName="isActive" binary id="isActive" />
                    <label for="isActive" class="text-sm cursor-pointer">Active</label>
                </div>
            }

            <div class="flex justify-end gap-2 pt-2 border-t border-surface-200 dark:border-surface-700">
                <p-button label="Cancel" severity="secondary" [outlined]="true"
                          (onClick)="cancelled.emit()" [disabled]="saving()" />
                <p-button type="submit" [label]="user() ? 'Update' : 'Create'"
                          icon="pi pi-check" [loading]="saving()" />
            </div>

        </form>
    `
})
export class UserFormComponent implements OnInit {
    user      = input<UserDto | null>(null);
    saved     = output<void>();
    cancelled = output<void>();

    private fb      = inject(FormBuilder);
    private userSvc = inject(UserService);
    private toast   = inject(ToastService);

    saving = signal(false);

    form = this.fb.group({
        firstName: ['', Validators.required],
        lastName:  ['', Validators.required],
        email:     ['', [Validators.required, Validators.email]],
        username:  [''],
        password:  [''],
        isActive:  [true]
    });

    ngOnInit(): void {
        const u = this.user();
        if (u) {
            this.form.patchValue({
                firstName: u.firstName,
                lastName:  u.lastName,
                email:     u.email,
                isActive:  u.isActive
            });
        } else {
            // Only username is required; password is optional (backend uses "User@123" if blank)
            this.form.get('username')!.setValidators(Validators.required);
            this.form.get('username')!.updateValueAndValidity();
        }
    }

    isInvalid(field: string): boolean {
        const c = this.form.get(field);
        return !!(c?.invalid && (c.dirty || c.touched));
    }

    onSubmit(): void {
        if (this.form.invalid) { this.form.markAllAsTouched(); return; }
        this.saving.set(true);
        const v = this.form.value;
        const u = this.user();

        if (u) {
            const dto: UpdateUserDto = {
                email:     v.email!,
                firstName: v.firstName!,
                lastName:  v.lastName!,
                isActive:  !!v.isActive
            };
            this.userSvc.update(u.id, dto).subscribe({
                next: res => {
                    if (res.success) this.saved.emit();
                    else this.toast.error(res.message);
                    this.saving.set(false);
                },
                error: () => { this.toast.error('Update failed.'); this.saving.set(false); }
            });
        } else {
            const DEFAULT_PASSWORD = 'User@123';
            const dto: CreateUserDto = {
                username:  v.username!,
                email:     v.email!,
                password:  v.password?.trim() || DEFAULT_PASSWORD,
                firstName: v.firstName!,
                lastName:  v.lastName!,
                roleIds:   []  // backend assigns default "User" role automatically
            };
            this.userSvc.create(dto).subscribe({
                next: res => {
                    if (res.success) this.saved.emit();
                    else this.toast.error(res.message);
                    this.saving.set(false);
                },
                error: () => { this.toast.error('Create failed.'); this.saving.set(false); }
            });
        }
    }
}
