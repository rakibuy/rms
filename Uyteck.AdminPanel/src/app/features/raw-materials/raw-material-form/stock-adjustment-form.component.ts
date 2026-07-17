// ============================================================
// stock-adjustment-form.component.ts – manual stock correction
// ============================================================
import { Component, inject, input, output, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { TextareaModule } from 'primeng/textarea';
import { InputNumberModule } from 'primeng/inputnumber';
import { SelectButtonModule } from 'primeng/selectbutton';
import { RawMaterialService } from '../services/raw-material.service';
import { RawMaterialDto, StockAdjustmentDto } from '../models/raw-material.models';
import { ToastService } from '@/app/core/services/toast.service';

@Component({
    selector: 'app-stock-adjustment-form',
    standalone: true,
    imports: [CommonModule, ReactiveFormsModule, ButtonModule, TextareaModule, InputNumberModule, SelectButtonModule],
    template: `
        <form [formGroup]="form" (ngSubmit)="onSubmit()" class="flex flex-col gap-4 pt-2">

            <div class="text-sm text-surface-600 dark:text-surface-300">
                Current stock: <strong>{{ material().currentStock }} {{ material().unit }}</strong>
            </div>

            <div>
                <label class="block text-sm font-medium mb-1">Direction *</label>
                <p-selectbutton formControlName="isIncrease" [options]="directionOptions" optionLabel="label" optionValue="value" styleClass="w-full" />
            </div>

            <div>
                <label class="block text-sm font-medium mb-1">Quantity *</label>
                <p-inputnumber formControlName="quantity" mode="decimal" [minFractionDigits]="0" [maxFractionDigits]="3"
                               [min]="0.001" styleClass="w-full" inputStyleClass="w-full" />
                @if (isInvalid('quantity')) {
                    <small class="text-red-500 text-xs">Quantity must be greater than zero.</small>
                }
            </div>

            <div>
                <label class="block text-sm font-medium mb-1">Notes</label>
                <textarea pTextarea formControlName="notes" rows="2" class="w-full" placeholder="Reason for adjustment"></textarea>
            </div>

            <div class="flex justify-end gap-2 pt-2 border-t border-surface-200 dark:border-surface-700">
                <p-button label="Cancel" severity="secondary" [outlined]="true"
                          (onClick)="cancelled.emit()" [disabled]="saving()" />
                <p-button type="submit" label="Save Adjustment" icon="pi pi-check" [loading]="saving()" />
            </div>

        </form>
    `
})
export class StockAdjustmentFormComponent {
    material  = input.required<RawMaterialDto>();
    saved     = output<void>();
    cancelled = output<void>();

    private fb             = inject(FormBuilder);
    private rawMaterialSvc = inject(RawMaterialService);
    private toast          = inject(ToastService);

    saving = signal(false);

    readonly directionOptions = [
        { label: 'Increase', value: true },
        { label: 'Decrease', value: false }
    ];

    form = this.fb.group({
        isIncrease: [true, Validators.required],
        quantity:   [0, [Validators.required, Validators.min(0.001)]],
        notes:      ['']
    });

    isInvalid(field: string): boolean {
        const c = this.form.get(field);
        return !!(c?.invalid && (c.dirty || c.touched));
    }

    onSubmit(): void {
        if (this.form.invalid) { this.form.markAllAsTouched(); return; }
        this.saving.set(true);
        const v = this.form.value;

        const dto: StockAdjustmentDto = {
            quantity:   v.quantity!,
            isIncrease: !!v.isIncrease,
            notes:      v.notes || undefined
        };

        this.rawMaterialSvc.adjustStock(this.material().id, dto).subscribe({
            next: res => {
                if (res.success) this.saved.emit();
                else this.toast.error(res.message);
                this.saving.set(false);
            },
            error: () => { this.toast.error('Adjustment failed.'); this.saving.set(false); }
        });
    }
}
