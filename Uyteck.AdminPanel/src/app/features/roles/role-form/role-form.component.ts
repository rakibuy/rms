// ============================================================
// role-form.component.ts – Create / Edit role
// ============================================================
import { Component, inject, input, output, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { TextareaModule } from 'primeng/textarea';
import { RoleService } from '../services/role.service';
import { RoleDto, CreateRoleDto, UpdateRoleDto } from '../models/role.models';
import { ToastService } from '@/app/core/services/toast.service';

@Component({
    selector: 'app-role-form',
    standalone: true,
    imports: [CommonModule, ReactiveFormsModule, ButtonModule, InputTextModule, SelectModule, TextareaModule],
    template: `
        <form [formGroup]="form" (ngSubmit)="onSubmit()" class="flex flex-col gap-4 pt-2">

            <div>
                <label class="block text-sm font-medium mb-1">Role Name *</label>
                <input pInputText formControlName="name" class="w-full" placeholder="e.g. Admin, Manager" />
                @if (isInvalid('name')) {
                    <small class="text-red-500 text-xs">Role name is required.</small>
                }
            </div>

            <div>
                <label class="block text-sm font-medium mb-1">Description</label>
                <textarea pTextarea formControlName="description" rows="3"
                          class="w-full" placeholder="Describe this role..."></textarea>
            </div>

            <div>
                <label class="block text-sm font-medium mb-1">Parent Role</label>
                <p-select
                    formControlName="parentRoleId"
                    [options]="parentOptions()"
                    optionLabel="name"
                    optionValue="id"
                    placeholder="None (top-level role)"
                    [showClear]="true"
                    styleClass="w-full"
                />
            </div>

            <div class="flex justify-end gap-2 pt-2 border-t border-surface-200 dark:border-surface-700">
                <p-button label="Cancel" severity="secondary" [outlined]="true"
                          (onClick)="cancelled.emit()" [disabled]="saving()" />
                <p-button type="submit" [label]="role() ? 'Update' : 'Create'"
                          icon="pi pi-check" [loading]="saving()" />
            </div>

        </form>
    `
})
export class RoleFormComponent implements OnInit {
    role     = input<RoleDto | null>(null);
    allRoles = input<RoleDto[]>([]);
    saved     = output<void>();
    cancelled = output<void>();

    private fb      = inject(FormBuilder);
    private roleSvc = inject(RoleService);
    private toast   = inject(ToastService);

    saving = signal(false);

    form = this.fb.group({
        name:         ['', Validators.required],
        description:  [''],
        parentRoleId: [null as number | null]
    });

    parentOptions = signal<RoleDto[]>([]);

    ngOnInit(): void {
        const r = this.role();
        this.parentOptions.set(
            this.allRoles().filter(role => !r || role.id !== r.id)
        );
        if (r) {
            this.form.patchValue({
                name:         r.name,
                description:  r.description,
                parentRoleId: r.parentRoleId
            });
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
        const r = this.role();

        const dto: CreateRoleDto | UpdateRoleDto = {
            name:         v.name!,
            description:  v.description ?? '',
            parentRoleId: v.parentRoleId ?? null
        };

        const req = r
            ? this.roleSvc.update(r.id, dto)
            : this.roleSvc.create(dto);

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
