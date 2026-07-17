// ============================================================
// stock-transfer-form.component.ts – Create a stock transfer request (PENDING)
// ============================================================
import { Component, inject, output, OnInit, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { TextareaModule } from 'primeng/textarea';
import { SelectModule } from 'primeng/select';
import { InputNumberModule } from 'primeng/inputnumber';
import { StockTransferService } from '../services/stock-transfer.service';
import { CreateStockTransferDto } from '../models/stock-transfer.models';
import { BranchService } from '@/app/features/branches/services/branch.service';
import { BranchDto } from '@/app/features/branches/models/branch.models';
import { RawMaterialService } from '@/app/features/raw-materials/services/raw-material.service';
import { RawMaterialDto } from '@/app/features/raw-materials/models/raw-material.models';
import { ToastService } from '@/app/core/services/toast.service';

@Component({
    selector: 'app-stock-transfer-form',
    standalone: true,
    imports: [CommonModule, ReactiveFormsModule, ButtonModule, TextareaModule, SelectModule, InputNumberModule],
    template: `
        <form [formGroup]="form" (ngSubmit)="onSubmit()" class="flex flex-col gap-4 pt-2">

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                    <label class="block text-sm font-medium mb-1">From Branch *</label>
                    <p-select
                        formControlName="fromBranchId"
                        [options]="branchOptions()"
                        optionLabel="name"
                        optionValue="id"
                        placeholder="Select source branch"
                        [filter]="true"
                        filterBy="name"
                        styleClass="w-full"
                        (onChange)="onFromBranchChange($event.value)"
                    />
                    @if (isInvalid('fromBranchId')) {
                        <small class="text-red-500 text-xs">Source branch is required.</small>
                    }
                </div>
                <div>
                    <label class="block text-sm font-medium mb-1">To Branch *</label>
                    <p-select
                        formControlName="toBranchId"
                        [options]="toBranchOptions()"
                        optionLabel="name"
                        optionValue="id"
                        placeholder="Select destination branch"
                        [filter]="true"
                        filterBy="name"
                        styleClass="w-full"
                    />
                    @if (isInvalid('toBranchId')) {
                        <small class="text-red-500 text-xs">Destination branch is required.</small>
                    }
                </div>
            </div>

            <div>
                <label class="block text-sm font-medium mb-1">Raw Material (at source branch) *</label>
                <p-select
                    formControlName="fromRawMaterialId"
                    [options]="rawMaterialOptions()"
                    optionLabel="name"
                    optionValue="id"
                    placeholder="Select a branch first"
                    [filter]="true"
                    filterBy="name"
                    styleClass="w-full"
                />
                @if (isInvalid('fromRawMaterialId')) {
                    <small class="text-red-500 text-xs">Raw material is required.</small>
                }
                @if (selectedMaterial(); as m) {
                    <small class="text-muted-color text-xs">Available stock: {{ m.currentStock }} {{ m.unit }}</small>
                }
            </div>

            <div>
                <label class="block text-sm font-medium mb-1">Quantity *</label>
                <p-inputnumber formControlName="quantity" mode="decimal" [minFractionDigits]="0" [maxFractionDigits]="3"
                               [min]="0.001" placeholder="Quantity to transfer" styleClass="w-full" inputStyleClass="w-full" />
                @if (isInvalid('quantity')) {
                    <small class="text-red-500 text-xs">Quantity must be greater than zero.</small>
                }
            </div>

            <div>
                <label class="block text-sm font-medium mb-1">Notes</label>
                <textarea pTextarea formControlName="notes" rows="2" class="w-full" placeholder="Optional notes"></textarea>
            </div>

            <div class="flex justify-end gap-2 pt-2 border-t border-surface-200 dark:border-surface-700">
                <p-button label="Cancel" severity="secondary" [outlined]="true"
                          (onClick)="cancelled.emit()" [disabled]="saving()" />
                <p-button type="submit" label="Request Transfer" icon="pi pi-check" [loading]="saving()" />
            </div>

        </form>
    `
})
export class StockTransferFormComponent implements OnInit {
    saved     = output<void>();
    cancelled = output<void>();

    private fb              = inject(FormBuilder);
    private stockTransferSvc = inject(StockTransferService);
    private branchSvc        = inject(BranchService);
    private rawMaterialSvc   = inject(RawMaterialService);
    private toast            = inject(ToastService);

    saving = signal(false);
    branchOptions      = signal<BranchDto[]>([]);
    rawMaterialOptions = signal<RawMaterialDto[]>([]);

    toBranchOptions = computed(() =>
        this.branchOptions().filter(b => b.id !== this.form?.get('fromBranchId')?.value));

    selectedMaterial = computed(() =>
        this.rawMaterialOptions().find(m => m.id === this.form?.get('fromRawMaterialId')?.value) ?? null);

    form = this.fb.group({
        fromBranchId:      [null as number | null, Validators.required],
        toBranchId:        [null as number | null, Validators.required],
        fromRawMaterialId: [null as number | null, Validators.required],
        quantity:          [0, [Validators.required, Validators.min(0.001)]],
        notes:             ['']
    });

    ngOnInit(): void {
        this.loadBranches();
    }

    private loadBranches(): void {
        this.branchSvc.getAll().subscribe({ next: res => { if (res.success) this.branchOptions.set(res.data); } });
    }

    onFromBranchChange(branchId: number): void {
        this.form.patchValue({ fromRawMaterialId: null });
        this.rawMaterialOptions.set([]);
        if (!branchId) return;

        this.rawMaterialSvc.getPaged({ page: 1, pageSize: 500, branchId, sortField: 'name', sortOrder: 1 }).subscribe({
            next: res => { if (res.success) this.rawMaterialOptions.set(res.data.items); }
        });
    }

    isInvalid(field: string): boolean {
        const c = this.form.get(field);
        return !!(c?.invalid && (c.dirty || c.touched));
    }

    onSubmit(): void {
        if (this.form.invalid) {
            this.form.markAllAsTouched();
            return;
        }
        this.saving.set(true);
        const v = this.form.value;

        const dto: CreateStockTransferDto = {
            fromBranchId:      v.fromBranchId!,
            toBranchId:        v.toBranchId!,
            fromRawMaterialId: v.fromRawMaterialId!,
            quantity:          v.quantity!,
            notes:             v.notes || undefined
        };

        this.stockTransferSvc.create(dto).subscribe({
            next: res => {
                if (res.success) this.saved.emit();
                else this.toast.error(res.message);
                this.saving.set(false);
            },
            error: () => { this.toast.error('Operation failed.'); this.saving.set(false); }
        });
    }
}
