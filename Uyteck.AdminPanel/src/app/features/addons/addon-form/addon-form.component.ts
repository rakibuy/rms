// ============================================================
// addon-form.component.ts – Create / Edit addon
// ============================================================
import { Component, inject, input, output, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { InputNumberModule } from 'primeng/inputnumber';
import { CheckboxModule } from 'primeng/checkbox';
import { AddonService } from '../services/addon.service';
import { AddonDto, CreateAddonDto } from '../models/addon.models';
import { ToastService } from '@/app/core/services/toast.service';

@Component({
    selector: 'app-addon-form',
    standalone: true,
    imports: [CommonModule, ReactiveFormsModule, ButtonModule, InputTextModule, InputNumberModule, CheckboxModule],
    template: `
        <form [formGroup]="form" (ngSubmit)="onSubmit()" class="flex flex-col gap-4 pt-2">

            <div>
                <label class="block text-sm font-medium mb-1">Add-on Name *</label>
                <input pInputText formControlName="name" class="w-full" placeholder="e.g. Cheese" />
                @if (isInvalid('name')) {
                    <small class="text-red-500 text-xs">Add-on name is required.</small>
                }
            </div>

            <div>
                <label class="block text-sm font-medium mb-1">Extra Price *</label>
                <p-inputnumber formControlName="extraPrice" mode="decimal" [minFractionDigits]="2" [maxFractionDigits]="2"
                               [min]="0" styleClass="w-full" inputStyleClass="w-full" />
                @if (isInvalid('extraPrice')) {
                    <small class="text-red-500 text-xs">Extra price cannot be negative.</small>
                }
            </div>

            <div class="flex items-center gap-2">
                <p-checkbox formControlName="isActive" binary id="isActive" />
                <label for="isActive" class="text-sm cursor-pointer">Active</label>
            </div>

            <div class="flex justify-end gap-2 pt-2 border-t border-surface-200 dark:border-surface-700">
                <p-button label="Cancel" severity="secondary" [outlined]="true"
                          (onClick)="cancelled.emit()" [disabled]="saving()" />
                <p-button type="submit" [label]="addon() ? 'Update' : 'Create'"
                          icon="pi pi-check" [loading]="saving()" />
            </div>

        </form>
    `
})
export class AddonFormComponent implements OnInit {
    addon     = input<AddonDto | null>(null);
    saved     = output<void>();
    cancelled = output<void>();

    private fb       = inject(FormBuilder);
    private addonSvc = inject(AddonService);
    private toast     = inject(ToastService);

    saving = signal(false);

    form = this.fb.group({
        name:       ['', Validators.required],
        extraPrice: [0, [Validators.required, Validators.min(0)]],
        isActive:   [true]
    });

    ngOnInit(): void {
        const a = this.addon();
        if (a) {
            this.form.patchValue({
                name:       a.name,
                extraPrice: a.extraPrice,
                isActive:   a.isActive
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
        const a = this.addon();

        const dto: CreateAddonDto = {
            name:       v.name!,
            extraPrice: v.extraPrice ?? 0,
            isActive:   !!v.isActive
        };

        const req = a
            ? this.addonSvc.update(a.id, dto)
            : this.addonSvc.create(dto);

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
