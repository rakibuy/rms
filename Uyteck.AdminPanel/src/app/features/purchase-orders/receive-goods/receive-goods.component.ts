// ============================================================
// receive-goods.component.ts – record goods receipt against a purchase order's lines
// ============================================================
import { Component, inject, input, output, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormArray, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { InputNumberModule } from 'primeng/inputnumber';
import { DatePickerModule } from 'primeng/datepicker';
import { PurchaseOrderService } from '../services/purchase-order.service';
import { PurchaseOrderDto, ReceiveGoodsDto, ReceiveGoodsItemDto } from '../models/purchase-order.models';
import { ToastService } from '@/app/core/services/toast.service';

@Component({
    selector: 'app-receive-goods',
    standalone: true,
    imports: [CommonModule, ReactiveFormsModule, ButtonModule, InputNumberModule, DatePickerModule],
    template: `
        <form [formGroup]="form" (ngSubmit)="onSubmit()" class="flex flex-col gap-4 pt-2">

            <div class="text-sm text-muted-color">
                Enter the quantity received for each line still outstanding. Lines fully received are hidden.
            </div>

            <div class="flex flex-col gap-3">
                @for (line of lines.controls; track $index) {
                    <div [formGroup]="asGroup(line)" class="flex items-center gap-3 border-b border-surface-200 dark:border-surface-700 pb-2">
                        <div class="flex-1">
                            <div class="text-sm font-medium">{{ rawMaterialNames[$index] }}</div>
                            <div class="text-xs text-muted-color">Outstanding: {{ outstandingQuantities[$index] }}</div>
                        </div>
                        <p-inputnumber formControlName="quantityReceived" mode="decimal" [minFractionDigits]="0" [maxFractionDigits]="3"
                                       [min]="0" [max]="outstandingQuantities[$index]" placeholder="Qty received" styleClass="w-32" inputStyleClass="w-full" />
                        <p-datepicker formControlName="expiryDate" dateFormat="yy-mm-dd" placeholder="Expiry" [showIcon]="true" appendTo="body" styleClass="w-40" />
                    </div>
                }
            </div>

            <div class="flex justify-end gap-2 pt-2 border-t border-surface-200 dark:border-surface-700">
                <p-button label="Cancel" severity="secondary" [outlined]="true"
                          (onClick)="cancelled.emit()" [disabled]="saving()" />
                <p-button type="submit" label="Confirm Receipt" icon="pi pi-check" [loading]="saving()" />
            </div>

        </form>
    `
})
export class ReceiveGoodsComponent implements OnInit {
    order     = input.required<PurchaseOrderDto>();
    saved     = output<void>();
    cancelled = output<void>();

    private fb               = inject(FormBuilder);
    private purchaseOrderSvc = inject(PurchaseOrderService);
    private toast            = inject(ToastService);

    saving = signal(false);
    rawMaterialNames: string[] = [];
    outstandingQuantities: number[] = [];

    form = this.fb.group({
        lines: this.fb.array([])
    });

    get lines(): FormArray {
        return this.form.get('lines') as FormArray;
    }

    asGroup(control: any): FormGroup {
        return control as FormGroup;
    }

    ngOnInit(): void {
        const outstanding = this.order().items.filter(i => i.quantityReceived < i.quantityOrdered);
        for (const item of outstanding) {
            this.rawMaterialNames.push(item.rawMaterialName ?? `Raw Material #${item.rawMaterialId}`);
            this.outstandingQuantities.push(item.quantityOrdered - item.quantityReceived);
            this.lines.push(this.fb.group({
                purchaseOrderItemId: [item.id],
                quantityReceived:    [item.quantityOrdered - item.quantityReceived, [Validators.min(0)]],
                expiryDate:          [null as Date | null]
            }));
        }
    }

    onSubmit(): void {
        const values = this.lines.value as (ReceiveGoodsItemDto & { expiryDate: Date | null })[];
        const toReceive = values.filter(v => v.quantityReceived > 0);

        if (toReceive.length === 0) {
            this.toast.error('Enter at least one quantity to receive.');
            return;
        }

        this.saving.set(true);
        const dto: ReceiveGoodsDto = {
            items: toReceive.map(v => ({
                purchaseOrderItemId: v.purchaseOrderItemId,
                quantityReceived:    v.quantityReceived,
                expiryDate:          v.expiryDate ? (v.expiryDate as unknown as Date).toISOString() : undefined
            }))
        };

        this.purchaseOrderSvc.receiveGoods(this.order().id, dto).subscribe({
            next: res => {
                if (res.success) this.saved.emit();
                else this.toast.error(res.message);
                this.saving.set(false);
            },
            error: () => { this.toast.error('Receiving goods failed.'); this.saving.set(false); }
        });
    }
}
