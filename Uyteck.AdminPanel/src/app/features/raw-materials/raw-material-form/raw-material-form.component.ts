// ============================================================
// raw-material-form.component.ts – Create / Edit raw material
// ============================================================
import { Component, inject, input, output, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { InputNumberModule } from 'primeng/inputnumber';
import { SelectModule } from 'primeng/select';
import { CheckboxModule } from 'primeng/checkbox';
import { RawMaterialService } from '../services/raw-material.service';
import { RawMaterialDto, CreateRawMaterialDto } from '../models/raw-material.models';
import { BranchService } from '@/app/features/branches/services/branch.service';
import { BranchDto } from '@/app/features/branches/models/branch.models';
import { ToastService } from '@/app/core/services/toast.service';

@Component({
    selector: 'app-raw-material-form',
    standalone: true,
    imports: [CommonModule, ReactiveFormsModule, ButtonModule, InputTextModule, InputNumberModule, SelectModule, CheckboxModule],
    template: `
        <form [formGroup]="form" (ngSubmit)="onSubmit()" class="flex flex-col gap-4 pt-2">

            <div>
                <label class="block text-sm font-medium mb-1">Name *</label>
                <input pInputText formControlName="name" class="w-full" placeholder="e.g. Chicken Patty" />
                @if (isInvalid('name')) {
                    <small class="text-red-500 text-xs">Name is required.</small>
                }
            </div>

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                    <label class="block text-sm font-medium mb-1">Unit *</label>
                    <input pInputText formControlName="unit" class="w-full" placeholder="e.g. kg, liter, pcs" />
                    @if (isInvalid('unit')) {
                        <small class="text-red-500 text-xs">Unit is required.</small>
                    }
                </div>
                <div>
                    <label class="block text-sm font-medium mb-1">Reorder Level</label>
                    <p-inputnumber formControlName="reorderLevel" mode="decimal" [minFractionDigits]="0" [maxFractionDigits]="3"
                                   [min]="0" styleClass="w-full" inputStyleClass="w-full" />
                </div>
            </div>

            <div>
                <label class="block text-sm font-medium mb-1">Branch *</label>
                <p-select
                    formControlName="branchId"
                    [options]="branchOptions()"
                    optionLabel="name"
                    optionValue="id"
                    placeholder="Select a branch"
                    [filter]="true"
                    filterBy="name"
                    styleClass="w-full"
                />
                @if (isInvalid('branchId')) {
                    <small class="text-red-500 text-xs">Branch is required.</small>
                }
            </div>

            <div class="flex items-center gap-2">
                <p-checkbox formControlName="isActive" binary id="isActive" />
                <label for="isActive" class="text-sm cursor-pointer">Active</label>
            </div>

            <div class="flex justify-end gap-2 pt-2 border-t border-surface-200 dark:border-surface-700">
                <p-button label="Cancel" severity="secondary" [outlined]="true"
                          (onClick)="cancelled.emit()" [disabled]="saving()" />
                <p-button type="submit" [label]="material() ? 'Update' : 'Create'"
                          icon="pi pi-check" [loading]="saving()" />
            </div>

        </form>
    `
})
export class RawMaterialFormComponent implements OnInit {
    material  = input<RawMaterialDto | null>(null);
    saved     = output<void>();
    cancelled = output<void>();

    private fb              = inject(FormBuilder);
    private rawMaterialSvc  = inject(RawMaterialService);
    private branchSvc       = inject(BranchService);
    private toast           = inject(ToastService);

    saving = signal(false);
    branchOptions = signal<BranchDto[]>([]);

    form = this.fb.group({
        name:         ['', Validators.required],
        unit:         ['', Validators.required],
        reorderLevel: [0, [Validators.min(0)]],
        branchId:     [null as number | null, Validators.required],
        isActive:     [true]
    });

    ngOnInit(): void {
        this.loadBranches();

        const m = this.material();
        if (m) {
            this.form.patchValue({
                name:         m.name,
                unit:         m.unit,
                reorderLevel: m.reorderLevel,
                branchId:     m.branchId,
                isActive:     m.isActive
            });
        }
    }

    private loadBranches(): void {
        this.branchSvc.getAll().subscribe({ next: res => { if (res.success) this.branchOptions.set(res.data); } });
    }

    isInvalid(field: string): boolean {
        const c = this.form.get(field);
        return !!(c?.invalid && (c.dirty || c.touched));
    }

    onSubmit(): void {
        if (this.form.invalid) { this.form.markAllAsTouched(); return; }
        this.saving.set(true);
        const v = this.form.value;
        const m = this.material();

        const dto: CreateRawMaterialDto = {
            name:         v.name!,
            unit:         v.unit!,
            reorderLevel: v.reorderLevel ?? 0,
            branchId:     v.branchId!,
            isActive:     !!v.isActive
        };

        const req = m
            ? this.rawMaterialSvc.update(m.id, dto)
            : this.rawMaterialSvc.create(dto);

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
