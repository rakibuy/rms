// ============================================================
// purchase-order-form.component.ts – Create purchase order (DRAFT) with line items
// ============================================================
import { Component, inject, output, OnInit, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormArray, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { TextareaModule } from 'primeng/textarea';
import { SelectModule } from 'primeng/select';
import { InputNumberModule } from 'primeng/inputnumber';
import { DatePickerModule } from 'primeng/datepicker';
import { PurchaseOrderService } from '../services/purchase-order.service';
import { CreatePurchaseOrderDto, PurchaseOrderItemInputDto } from '../models/purchase-order.models';
import { SupplierService } from '@/app/features/suppliers/services/supplier.service';
import { SupplierDto } from '@/app/features/suppliers/models/supplier.models';
import { BranchService } from '@/app/features/branches/services/branch.service';
import { BranchDto } from '@/app/features/branches/models/branch.models';
import { RawMaterialService } from '@/app/features/raw-materials/services/raw-material.service';
import { RawMaterialDto } from '@/app/features/raw-materials/models/raw-material.models';
import { ToastService } from '@/app/core/services/toast.service';

@Component({
    selector: 'app-purchase-order-form',
    standalone: true,
    imports: [CommonModule, ReactiveFormsModule, ButtonModule, TextareaModule, SelectModule, InputNumberModule, DatePickerModule],
    template: `
        <form [formGroup]="form" (ngSubmit)="onSubmit()" class="flex flex-col gap-4 pt-2">

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                    <label class="block text-sm font-medium mb-1">Supplier *</label>
                    <p-select
                        formControlName="supplierId"
                        [options]="supplierOptions()"
                        optionLabel="companyName"
                        optionValue="id"
                        placeholder="Select a supplier"
                        [filter]="true"
                        filterBy="companyName"
                        styleClass="w-full"
                    />
                    @if (isInvalid('supplierId')) {
                        <small class="text-red-500 text-xs">Supplier is required.</small>
                    }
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
            </div>

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                    <label class="block text-sm font-medium mb-1">Order Date *</label>
                    <p-datepicker formControlName="orderDate" dateFormat="yy-mm-dd" [showIcon]="true" appendTo="body" styleClass="w-full" />
                </div>
                <div>
                    <label class="block text-sm font-medium mb-1">Expected Delivery Date</label>
                    <p-datepicker formControlName="expectedDeliveryDate" dateFormat="yy-mm-dd" [showIcon]="true" [showClear]="true" appendTo="body" styleClass="w-full" />
                </div>
            </div>

            <div>
                <label class="block text-sm font-medium mb-1">Notes</label>
                <textarea pTextarea formControlName="notes" rows="2" class="w-full" placeholder="Purchase order notes"></textarea>
            </div>

            <!-- Line items -->
            <div>
                <div class="flex items-center justify-between mb-2">
                    <label class="block text-sm font-medium">Items *</label>
                    <p-button type="button" label="Add Item" icon="pi pi-plus" size="small" [text]="true" (onClick)="addItem()" />
                </div>
                @if (items.length === 0) {
                    <div class="text-xs text-muted-color italic">At least one item is required.</div>
                }
                <div class="flex flex-col gap-2">
                    @for (item of items.controls; track $index) {
                        <div [formGroup]="asGroup(item)" class="flex items-center gap-2">
                            <p-select
                                formControlName="rawMaterialId"
                                [options]="rawMaterialOptions()"
                                optionLabel="name"
                                optionValue="id"
                                placeholder="Raw material"
                                [filter]="true"
                                filterBy="name"
                                styleClass="flex-1"
                            />
                            <p-inputnumber formControlName="quantityOrdered" mode="decimal" [minFractionDigits]="0" [maxFractionDigits]="3"
                                           [min]="0.001" placeholder="Qty" styleClass="w-28" inputStyleClass="w-full" />
                            <p-inputnumber formControlName="unitCost" mode="decimal" [minFractionDigits]="2" [maxFractionDigits]="2"
                                           [min]="0" placeholder="Unit Cost" styleClass="w-32" inputStyleClass="w-full" />
                            <p-button type="button" icon="pi pi-trash" size="small" severity="danger" [text]="true" (onClick)="removeItem($index)" />
                        </div>
                    }
                </div>
            </div>

            @if (items.length > 0) {
                <div class="flex items-center justify-end p-3 rounded-md bg-surface-50 dark:bg-surface-800 text-sm">
                    <span class="text-surface-600 dark:text-surface-300">Total: <strong class="text-primary">{{ estimatedTotal().toFixed(2) }}</strong></span>
                </div>
            }

            <div class="flex justify-end gap-2 pt-2 border-t border-surface-200 dark:border-surface-700">
                <p-button label="Cancel" severity="secondary" [outlined]="true"
                          (onClick)="cancelled.emit()" [disabled]="saving()" />
                <p-button type="submit" label="Create Draft" icon="pi pi-check" [loading]="saving()" />
            </div>

        </form>
    `
})
export class PurchaseOrderFormComponent implements OnInit {
    saved     = output<void>();
    cancelled = output<void>();

    private fb                = inject(FormBuilder);
    private purchaseOrderSvc  = inject(PurchaseOrderService);
    private supplierSvc       = inject(SupplierService);
    private branchSvc         = inject(BranchService);
    private rawMaterialSvc    = inject(RawMaterialService);
    private toast             = inject(ToastService);

    saving = signal(false);
    supplierOptions    = signal<SupplierDto[]>([]);
    branchOptions      = signal<BranchDto[]>([]);
    rawMaterialOptions = signal<RawMaterialDto[]>([]);

    form = this.fb.group({
        supplierId:           [null as number | null, Validators.required],
        branchId:             [null as number | null, Validators.required],
        orderDate:             [new Date(), Validators.required],
        expectedDeliveryDate:  [null as Date | null],
        notes:                 [''],
        items:                 this.fb.array([])
    });

    get items(): FormArray {
        return this.form.get('items') as FormArray;
    }

    asGroup(control: any): FormGroup {
        return control as FormGroup;
    }

    estimatedTotal = computed(() => {
        const values = this.items.value as PurchaseOrderItemInputDto[];
        return (values ?? []).reduce((sum, i) => sum + (i.quantityOrdered || 0) * (i.unitCost || 0), 0);
    });

    ngOnInit(): void {
        this.loadLookups();
        this.addItem();
    }

    private loadLookups(): void {
        this.supplierSvc.getPaged({ page: 1, pageSize: 500, sortField: 'companyName', sortOrder: 1 }).subscribe({
            next: res => { if (res.success) this.supplierOptions.set(res.data.items.filter(s => s.isActive)); }
        });
        this.branchSvc.getAll().subscribe({ next: res => { if (res.success) this.branchOptions.set(res.data); } });
        this.rawMaterialSvc.getPaged({ page: 1, pageSize: 500, sortField: 'name', sortOrder: 1 }).subscribe({
            next: res => { if (res.success) this.rawMaterialOptions.set(res.data.items); }
        });
    }

    private buildItemGroup(): FormGroup {
        return this.fb.group({
            rawMaterialId:   [null as number | null, Validators.required],
            quantityOrdered: [0, [Validators.required, Validators.min(0.001)]],
            unitCost:        [0, [Validators.required, Validators.min(0)]]
        });
    }

    addItem(): void {
        this.items.push(this.buildItemGroup());
    }

    removeItem(index: number): void {
        this.items.removeAt(index);
    }

    isInvalid(field: string): boolean {
        const c = this.form.get(field);
        return !!(c?.invalid && (c.dirty || c.touched));
    }

    onSubmit(): void {
        if (this.form.invalid || this.items.length === 0) {
            this.form.markAllAsTouched();
            if (this.items.length === 0) this.toast.error('At least one item is required.');
            return;
        }
        this.saving.set(true);
        const v = this.form.value;

        const dto: CreatePurchaseOrderDto = {
            supplierId:            v.supplierId!,
            branchId:              v.branchId!,
            orderDate:             (v.orderDate as Date).toISOString(),
            expectedDeliveryDate:  v.expectedDeliveryDate ? (v.expectedDeliveryDate as Date).toISOString() : undefined,
            notes:                 v.notes || undefined,
            items:                 (v.items as PurchaseOrderItemInputDto[]) ?? []
        };

        this.purchaseOrderSvc.create(dto).subscribe({
            next: res => {
                if (res.success) this.saved.emit();
                else this.toast.error(res.message);
                this.saving.set(false);
            },
            error: () => { this.toast.error('Operation failed.'); this.saving.set(false); }
        });
    }
}
