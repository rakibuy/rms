// ============================================================
// menu-category-form.component.ts – Create / Edit menu category
// ============================================================
import { Component, inject, input, output, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { TextareaModule } from 'primeng/textarea';
import { SelectModule } from 'primeng/select';
import { InputNumberModule } from 'primeng/inputnumber';
import { CheckboxModule } from 'primeng/checkbox';
import { MenuCategoryService } from '../services/menu-category.service';
import { MenuCategoryDto, CreateMenuCategoryDto } from '../models/menu-category.models';
import { BranchService } from '@/app/features/branches/services/branch.service';
import { BranchDto } from '@/app/features/branches/models/branch.models';
import { ToastService } from '@/app/core/services/toast.service';

@Component({
    selector: 'app-menu-category-form',
    standalone: true,
    imports: [CommonModule, ReactiveFormsModule, ButtonModule, InputTextModule, TextareaModule, SelectModule, InputNumberModule, CheckboxModule],
    template: `
        <form [formGroup]="form" (ngSubmit)="onSubmit()" class="flex flex-col gap-4 pt-2">

            <div>
                <label class="block text-sm font-medium mb-1">Category Name *</label>
                <input pInputText formControlName="name" class="w-full" placeholder="e.g. Appetizers" />
                @if (isInvalid('name')) {
                    <small class="text-red-500 text-xs">Category name is required.</small>
                }
            </div>

            <div>
                <label class="block text-sm font-medium mb-1">Description</label>
                <textarea pTextarea formControlName="description" rows="2"
                          class="w-full" placeholder="Category description"></textarea>
            </div>

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                    <label class="block text-sm font-medium mb-1">Display Order</label>
                    <p-inputnumber formControlName="displayOrder" [showButtons]="true" styleClass="w-full" inputStyleClass="w-full" />
                </div>
                <div>
                    <label class="block text-sm font-medium mb-1">Branch</label>
                    <p-select
                        formControlName="branchId"
                        [options]="branchOptions()"
                        optionLabel="name"
                        optionValue="id"
                        placeholder="All Branches"
                        [showClear]="true"
                        [filter]="true"
                        filterBy="name"
                        styleClass="w-full"
                    />
                </div>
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
export class MenuCategoryFormComponent implements OnInit {
    category  = input<MenuCategoryDto | null>(null);
    saved     = output<void>();
    cancelled = output<void>();

    private fb          = inject(FormBuilder);
    private categorySvc = inject(MenuCategoryService);
    private branchSvc    = inject(BranchService);
    private toast        = inject(ToastService);

    saving = signal(false);
    branchOptions = signal<BranchDto[]>([]);

    form = this.fb.group({
        name:         ['', Validators.required],
        description:  [''],
        displayOrder: [0],
        branchId:     [null as number | null],
        isActive:     [true]
    });

    ngOnInit(): void {
        this.loadBranches();

        const c = this.category();
        if (c) {
            this.form.patchValue({
                name:         c.name,
                description:  c.description ?? '',
                displayOrder: c.displayOrder,
                branchId:     c.branchId,
                isActive:     c.isActive
            });
        }
    }

    private loadBranches(): void {
        this.branchSvc.getAll().subscribe({
            next: res => { if (res.success) this.branchOptions.set(res.data); }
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
        const c = this.category();

        const dto: CreateMenuCategoryDto = {
            name:         v.name!,
            description:  v.description || undefined,
            displayOrder: v.displayOrder ?? 0,
            branchId:     v.branchId ?? null,
            isActive:     !!v.isActive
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
