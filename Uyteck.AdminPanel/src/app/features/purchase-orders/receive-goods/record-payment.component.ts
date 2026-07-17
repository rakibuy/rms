// ============================================================
// record-payment.component.ts – record a payment against a purchase order's due amount
// ============================================================
import { Component, inject, input, output, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { InputNumberModule } from 'primeng/inputnumber';
import { PurchaseOrderService } from '../services/purchase-order.service';
import { PurchaseOrderDto, RecordPurchasePaymentDto } from '../models/purchase-order.models';
import { ToastService } from '@/app/core/services/toast.service';

@Component({
    selector: 'app-record-payment',
    standalone: true,
    imports: [CommonModule, ReactiveFormsModule, ButtonModule, InputNumberModule],
    template: `
        <form [formGroup]="form" (ngSubmit)="onSubmit()" class="flex flex-col gap-4 pt-2">

            <div class="text-sm text-surface-600 dark:text-surface-300">
                Due amount: <strong>{{ order().dueAmount.toFixed(2) }}</strong>
            </div>

            <div>
                <label class="block text-sm font-medium mb-1">Payment Amount *</label>
                <p-inputnumber formControlName="amount" mode="decimal" [minFractionDigits]="2" [maxFractionDigits]="2"
                               [min]="0.01" [max]="order().dueAmount" styleClass="w-full" inputStyleClass="w-full" />
                @if (isInvalid('amount')) {
                    <small class="text-red-500 text-xs">Enter a valid amount up to the due amount.</small>
                }
            </div>

            <div class="flex justify-end gap-2 pt-2 border-t border-surface-200 dark:border-surface-700">
                <p-button label="Cancel" severity="secondary" [outlined]="true"
                          (onClick)="cancelled.emit()" [disabled]="saving()" />
                <p-button type="submit" label="Record Payment" icon="pi pi-check" [loading]="saving()" />
            </div>

        </form>
    `
})
export class RecordPaymentComponent {
    order     = input.required<PurchaseOrderDto>();
    saved     = output<void>();
    cancelled = output<void>();

    private fb               = inject(FormBuilder);
    private purchaseOrderSvc = inject(PurchaseOrderService);
    private toast            = inject(ToastService);

    saving = signal(false);

    form = this.fb.group({
        amount: [0, [Validators.required, Validators.min(0.01)]]
    });

    isInvalid(field: string): boolean {
        const c = this.form.get(field);
        return !!(c?.invalid && (c.dirty || c.touched));
    }

    onSubmit(): void {
        if (this.form.invalid) { this.form.markAllAsTouched(); return; }
        this.saving.set(true);

        const dto: RecordPurchasePaymentDto = { amount: this.form.value.amount! };

        this.purchaseOrderSvc.recordPayment(this.order().id, dto).subscribe({
            next: res => {
                if (res.success) this.saved.emit();
                else this.toast.error(res.message);
                this.saving.set(false);
            },
            error: () => { this.toast.error('Recording payment failed.'); this.saving.set(false); }
        });
    }
}
