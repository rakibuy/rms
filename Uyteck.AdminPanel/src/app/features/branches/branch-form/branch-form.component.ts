// ============================================================
// branch-form.component.ts – Create / Edit branch
// ============================================================
import { Component, inject, input, output, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { TextareaModule } from 'primeng/textarea';
import { SelectModule } from 'primeng/select';
import { CheckboxModule } from 'primeng/checkbox';
import { BranchService } from '../services/branch.service';
import { BranchDto, CreateBranchDto } from '../models/branch.models';
import { UserService } from '@/app/features/users/services/user.service';
import { UserDto } from '@/app/features/users/models/user.models';
import { ToastService } from '@/app/core/services/toast.service';

@Component({
    selector: 'app-branch-form',
    standalone: true,
    imports: [CommonModule, ReactiveFormsModule, ButtonModule, InputTextModule, TextareaModule, SelectModule, CheckboxModule],
    template: `
        <form [formGroup]="form" (ngSubmit)="onSubmit()" class="flex flex-col gap-4 pt-2">

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                    <label class="block text-sm font-medium mb-1">Branch Name *</label>
                    <input pInputText formControlName="name" class="w-full" placeholder="e.g. Gulshan Branch" />
                    @if (isInvalid('name')) {
                        <small class="text-red-500 text-xs">Branch name is required.</small>
                    }
                </div>
                <div>
                    <label class="block text-sm font-medium mb-1">Branch Code *</label>
                    <input pInputText formControlName="code" class="w-full" placeholder="e.g. DHK-01" />
                    @if (isInvalid('code')) {
                        <small class="text-red-500 text-xs">Branch code is required.</small>
                    }
                </div>
            </div>

            <div>
                <label class="block text-sm font-medium mb-1">Address</label>
                <textarea pTextarea formControlName="address" rows="2"
                          class="w-full" placeholder="Branch address"></textarea>
            </div>

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                    <label class="block text-sm font-medium mb-1">Phone</label>
                    <input pInputText formControlName="phone" class="w-full" placeholder="Phone number" />
                </div>
                <div>
                    <label class="block text-sm font-medium mb-1">Email</label>
                    <input pInputText formControlName="email" type="email" class="w-full" placeholder="Branch email" />
                    @if (isInvalid('email')) {
                        <small class="text-red-500 text-xs">Valid email required.</small>
                    }
                </div>
            </div>

            <div>
                <label class="block text-sm font-medium mb-1">Manager</label>
                <p-select
                    formControlName="managerUserId"
                    [options]="managerOptions()"
                    optionLabel="username"
                    optionValue="id"
                    placeholder="Select a manager"
                    [showClear]="true"
                    [filter]="true"
                    filterBy="username,email"
                    styleClass="w-full"
                />
            </div>

            <div class="flex items-center gap-2">
                <p-checkbox formControlName="isActive" binary id="isActive" />
                <label for="isActive" class="text-sm cursor-pointer">Active</label>
            </div>

            <div class="flex justify-end gap-2 pt-2 border-t border-surface-200 dark:border-surface-700">
                <p-button label="Cancel" severity="secondary" [outlined]="true"
                          (onClick)="cancelled.emit()" [disabled]="saving()" />
                <p-button type="submit" [label]="branch() ? 'Update' : 'Create'"
                          icon="pi pi-check" [loading]="saving()" />
            </div>

        </form>
    `
})
export class BranchFormComponent implements OnInit {
    branch    = input<BranchDto | null>(null);
    saved     = output<void>();
    cancelled = output<void>();

    private fb        = inject(FormBuilder);
    private branchSvc  = inject(BranchService);
    private userSvc    = inject(UserService);
    private toast      = inject(ToastService);

    saving = signal(false);
    managerOptions = signal<UserDto[]>([]);

    form = this.fb.group({
        name:          ['', Validators.required],
        code:          ['', Validators.required],
        address:       [''],
        phone:         [''],
        email:         ['', Validators.email],
        managerUserId: [null as number | null],
        isActive:      [true]
    });

    ngOnInit(): void {
        this.loadManagers();

        const b = this.branch();
        if (b) {
            this.form.patchValue({
                name:          b.name,
                code:          b.code,
                address:       b.address ?? '',
                phone:         b.phone ?? '',
                email:         b.email ?? '',
                managerUserId: b.managerUserId,
                isActive:      b.isActive
            });
        }
    }

    private loadManagers(): void {
        this.userSvc.getPaged({ page: 1, pageSize: 200 }).subscribe({
            next: res => {
                if (res.success) this.managerOptions.set(res.data.items);
            }
        });
    }

    isInvalid(field: string): boolean {
        const c = this.form.get(field);
        return !!(c?.invalid && (c.dirty || c.touched));
    }

    onSubmit(): void {
        if (this.form.invalid) { this.form.markAllAsTouched(); return; }
        this.saving.set(true);
        const v = this.form.value;
        const b = this.branch();

        const dto: CreateBranchDto = {
            name:          v.name!,
            code:          v.code!,
            address:       v.address || undefined,
            phone:         v.phone || undefined,
            email:         v.email || undefined,
            managerUserId: v.managerUserId ?? null,
            isActive:      !!v.isActive
        };

        const req = b
            ? this.branchSvc.update(b.id, dto)
            : this.branchSvc.create(dto);

        req.subscribe({
            next: res => {
                if (res.success) this.saved.emit();
                else this.toast.error(res.message);
                this.saving.set(false);
            },
            error: () => { this.toast.error('Operation failed.'); this.saving.set(false); }
        });
    }
}
