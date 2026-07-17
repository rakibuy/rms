// ============================================================
// expense-category-form.component.ts – Create / Edit expense category
// ============================================================
import { Component, inject, input, output, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { TextareaModule } from 'primeng/textarea';
import { CheckboxModule } from 'primeng/checkbox';
import { ExpenseCategoryService } from '../services/expense-category.service';
import { ExpenseCategoryDto, CreateExpenseCategoryDto } from '../models/expense-category.models';
import { ToastService } from '@/app/core/services/toast.service';

@Component({
    selector: 'app-expense-category-form',
    standalone: true,
    imports: [CommonModule, ReactiveFormsModule, ButtonModule, InputTextModule, TextareaModule, CheckboxModule],
    template: `
        <form [formGroup]="form" (ngSubmit)="onSubmit()" class="flex flex-col gap-4 pt-2">

            <div>
                <label class="block text-sm font-medium mb-1">Name *</label>
                <input pInputText formControlName="name" class="w-full" placeholder="e.g. Utilities" />
                @if (isInvalid('name')) {
                    <small class="text-red-500 text-xs">Name is required.</small>
                }
            </div>

            <div>
                <label class="block text-sm font-medium mb-1">Description</label>
                <textarea pTextarea formControlName="description" rows="3" class="w-full"></textarea>
            </div>

            <div class="flex items-center gap-2">
                <p-checkbox formControlName="isActive" binary id="isActive" />
                <label for="isActive" class="text-sm cursor-pointer">Active</label>
            </div>

            <div class="flex justify-end gap-2 pt-2 border-t border-surface-200 dark:border-surface-700">
                <p-button label="Cancel" severity="secondary" [outlined]="true"
                          (onClick)="cancelled.emit()" [disabled]="saving()" />
                <p-button type="submit" [label]="category() ? 'Update' : 'Create'"
                          icon="pi pi-check" [loading]="saving()" />
            </div>

        </form>
    `
})
export class ExpenseCategoryFormComponent implements OnInit {
    category  = input<ExpenseCategoryDto | null>(null);
    saved     = output<void>();
    cancelled = output<void>();

    private fb          = inject(FormBuilder);
    private categorySvc = inject(ExpenseCategoryService);
    private toast       = inject(ToastService);

    saving = signal(false);

    form = this.fb.group({
        name:        ['', Validators.required],
        description: [''],
        isActive:    [true]
    });

    ngOnInit(): void {
        const c = this.category();
        if (c) {
            this.form.patchValue({
                name:        c.name,
                description: c.description ?? '',
                isActive:    c.isActive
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
        const c = this.category();

        const dto: CreateExpenseCategoryDto = {
            name:        v.name!,
            description: v.description || undefined,
            isActive:    !!v.isActive
        };

        const req = c
            ? this.categorySvc.update(c.id, dto)
            : this.categorySvc.create(dto);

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
