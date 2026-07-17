// ============================================================
// membership-level-form.component.ts – Create / Edit membership level
// ============================================================
import { Component, inject, input, output, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { InputNumberModule } from 'primeng/inputnumber';
import { CheckboxModule } from 'primeng/checkbox';
import { MembershipLevelService } from '../services/membership-level.service';
import { MembershipLevelDto, CreateMembershipLevelDto } from '../models/membership-level.models';
import { ToastService } from '@/app/core/services/toast.service';

@Component({
    selector: 'app-membership-level-form',
    standalone: true,
    imports: [CommonModule, ReactiveFormsModule, ButtonModule, InputTextModule, InputNumberModule, CheckboxModule],
    template: `
        <form [formGroup]="form" (ngSubmit)="onSubmit()" class="flex flex-col gap-4 pt-2">

            <div>
                <label class="block text-sm font-medium mb-1">Name *</label>
                <input pInputText formControlName="name" class="w-full" placeholder="e.g. Gold" />
                @if (isInvalid('name')) {
                    <small class="text-red-500 text-xs">Name is required.</small>
                }
            </div>

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                    <label class="block text-sm font-medium mb-1">Min Points Required *</label>
                    <p-inputnumber formControlName="minPointsRequired" [min]="0" styleClass="w-full" inputStyleClass="w-full" />
                </div>
                <div>
                    <label class="block text-sm font-medium mb-1">Discount % *</label>
                    <p-inputnumber formControlName="discountPercent" mode="decimal" [minFractionDigits]="2" [maxFractionDigits]="2"
                                   [min]="0" [max]="100" suffix=" %" styleClass="w-full" inputStyleClass="w-full" />
                </div>
            </div>

            <div>
                <label class="block text-sm font-medium mb-1">Display Order</label>
                <p-inputnumber formControlName="displayOrder" [min]="0" styleClass="w-full" inputStyleClass="w-full" />
            </div>

            <div class="flex items-center gap-2">
                <p-checkbox formControlName="isActive" binary id="isActive" />
                <label for="isActive" class="text-sm cursor-pointer">Active</label>
            </div>

            <div class="flex justify-end gap-2 pt-2 border-t border-surface-200 dark:border-surface-700">
                <p-button label="Cancel" severity="secondary" [outlined]="true"
                          (onClick)="cancelled.emit()" [disabled]="saving()" />
                <p-button type="submit" [label]="level() ? 'Update' : 'Create'"
                          icon="pi pi-check" [loading]="saving()" />
            </div>

        </form>
    `
})
export class MembershipLevelFormComponent implements OnInit {
    level     = input<MembershipLevelDto | null>(null);
    saved     = output<void>();
    cancelled = output<void>();

    private fb      = inject(FormBuilder);
    private levelSvc = inject(MembershipLevelService);
    private toast    = inject(ToastService);

    saving = signal(false);

    form = this.fb.group({
        name:              ['', Validators.required],
        minPointsRequired: [0, [Validators.required, Validators.min(0)]],
        discountPercent:   [0, [Validators.required, Validators.min(0), Validators.max(100)]],
        displayOrder:      [0],
        isActive:          [true]
    });

    ngOnInit(): void {
        const l = this.level();
        if (l) {
            this.form.patchValue({
                name:              l.name,
                minPointsRequired: l.minPointsRequired,
                discountPercent:   l.discountPercent,
                displayOrder:      l.displayOrder,
                isActive:          l.isActive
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
        const l = this.level();

        const dto: CreateMembershipLevelDto = {
            name:              v.name!,
            minPointsRequired: v.minPointsRequired ?? 0,
            discountPercent:   v.discountPercent ?? 0,
            displayOrder:      v.displayOrder ?? 0,
            isActive:          !!v.isActive
        };

        const req = l
            ? this.levelSvc.update(l.id, dto)
            : this.levelSvc.create(dto);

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
