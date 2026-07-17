// ============================================================
// table-form.component.ts – Create / Edit restaurant table
// ============================================================
import { Component, inject, input, output, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { InputNumberModule } from 'primeng/inputnumber';
import { SelectModule } from 'primeng/select';
import { CheckboxModule } from 'primeng/checkbox';
import { TableService } from '../services/table.service';
import { RestaurantTableDto, CreateTableDto, TABLE_STATUS_OPTIONS } from '../models/table.models';
import { BranchService } from '@/app/features/branches/services/branch.service';
import { BranchDto } from '@/app/features/branches/models/branch.models';
import { ToastService } from '@/app/core/services/toast.service';

@Component({
    selector: 'app-table-form',
    standalone: true,
    imports: [CommonModule, ReactiveFormsModule, ButtonModule, InputTextModule, InputNumberModule, SelectModule, CheckboxModule],
    template: `
        <form [formGroup]="form" (ngSubmit)="onSubmit()" class="flex flex-col gap-4 pt-2">

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                    <label class="block text-sm font-medium mb-1">Table Number *</label>
                    <input pInputText formControlName="tableNumber" class="w-full" placeholder="e.g. T-01" />
                    @if (isInvalid('tableNumber')) {
                        <small class="text-red-500 text-xs">Table number is required.</small>
                    }
                </div>
                <div>
                    <label class="block text-sm font-medium mb-1">Capacity *</label>
                    <p-inputnumber formControlName="capacity" [min]="1" styleClass="w-full" inputStyleClass="w-full" />
                    @if (isInvalid('capacity')) {
                        <small class="text-red-500 text-xs">Capacity must be greater than 0.</small>
                    }
                </div>
            </div>

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                    <label class="block text-sm font-medium mb-1">Floor</label>
                    <input pInputText formControlName="floor" class="w-full" placeholder="e.g. Ground Floor" />
                </div>
                <div>
                    <label class="block text-sm font-medium mb-1">Area</label>
                    <input pInputText formControlName="area" class="w-full" placeholder="e.g. Terrace" />
                </div>
            </div>

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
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
                <div>
                    <label class="block text-sm font-medium mb-1">Status</label>
                    <p-select
                        formControlName="status"
                        [options]="statusOptions"
                        optionLabel="label"
                        optionValue="value"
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
                <p-button type="submit" [label]="table() ? 'Update' : 'Create'"
                          icon="pi pi-check" [loading]="saving()" />
            </div>

        </form>
    `
})
export class TableFormComponent implements OnInit {
    table     = input<RestaurantTableDto | null>(null);
    saved     = output<void>();
    cancelled = output<void>();

    private fb        = inject(FormBuilder);
    private tableSvc   = inject(TableService);
    private branchSvc  = inject(BranchService);
    private toast      = inject(ToastService);

    saving = signal(false);
    branchOptions = signal<BranchDto[]>([]);

    readonly statusOptions = TABLE_STATUS_OPTIONS;

    form = this.fb.group({
        tableNumber: ['', Validators.required],
        capacity:    [2, [Validators.required, Validators.min(1)]],
        floor:       [''],
        area:        [''],
        status:      ['AVAILABLE'],
        branchId:    [null as number | null, Validators.required],
        isActive:    [true]
    });

    ngOnInit(): void {
        this.loadBranches();

        const t = this.table();
        if (t) {
            this.form.patchValue({
                tableNumber: t.tableNumber,
                capacity:    t.capacity,
                floor:       t.floor ?? '',
                area:        t.area ?? '',
                status:      t.status,
                branchId:    t.branchId,
                isActive:    t.isActive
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
        const t = this.table();

        const dto: CreateTableDto = {
            tableNumber: v.tableNumber!,
            capacity:    v.capacity ?? 1,
            floor:       v.floor || undefined,
            area:        v.area || undefined,
            status:      v.status as CreateTableDto['status'],
            branchId:    v.branchId!,
            isActive:    !!v.isActive
        };

        const req = t
            ? this.tableSvc.update(t.id, dto)
            : this.tableSvc.create(dto);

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
