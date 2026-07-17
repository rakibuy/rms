// ============================================================
// supplier-form.component.ts – Create / Edit supplier
// ============================================================
import { Component, inject, input, output, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { TextareaModule } from 'primeng/textarea';
import { CheckboxModule } from 'primeng/checkbox';
import { SupplierService } from '../services/supplier.service';
import { SupplierDto, CreateSupplierDto } from '../models/supplier.models';
import { ToastService } from '@/app/core/services/toast.service';

@Component({
    selector: 'app-supplier-form',
    standalone: true,
    imports: [CommonModule, ReactiveFormsModule, ButtonModule, InputTextModule, TextareaModule, CheckboxModule],
    template: `
        <form [formGroup]="form" (ngSubmit)="onSubmit()" class="flex flex-col gap-4 pt-2">

            <div>
                <label class="block text-sm font-medium mb-1">Company Name *</label>
                <input pInputText formControlName="companyName" class="w-full" placeholder="e.g. Fresh Foods Ltd" />
                @if (isInvalid('companyName')) {
                    <small class="text-red-500 text-xs">Company name is required.</small>
                }
            </div>

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                    <label class="block text-sm font-medium mb-1">Contact Person</label>
                    <input pInputText formControlName="contactPerson" class="w-full" placeholder="Contact name" />
                </div>
                <div>
                    <label class="block text-sm font-medium mb-1">Phone</label>
                    <input pInputText formControlName="phone" class="w-full" placeholder="Phone number" />
                </div>
            </div>

            <div>
                <label class="block text-sm font-medium mb-1">Email</label>
                <input pInputText formControlName="email" type="email" class="w-full" placeholder="Supplier email" />
                @if (isInvalid('email')) {
                    <small class="text-red-500 text-xs">Valid email required.</small>
                }
            </div>

            <div>
                <label class="block text-sm font-medium mb-1">Address</label>
                <textarea pTextarea formControlName="address" rows="2" class="w-full" placeholder="Supplier address"></textarea>
            </div>

            <div class="flex items-center gap-2">
                <p-checkbox formControlName="isActive" binary id="isActive" />
                <label for="isActive" class="text-sm cursor-pointer">Active</label>
            </div>

            <div class="flex justify-end gap-2 pt-2 border-t border-surface-200 dark:border-surface-700">
                <p-button label="Cancel" severity="secondary" [outlined]="true"
                          (onClick)="cancelled.emit()" [disabled]="saving()" />
                <p-button type="submit" [label]="supplier() ? 'Update' : 'Create'"
                          icon="pi pi-check" [loading]="saving()" />
            </div>

        </form>
    `
})
export class SupplierFormComponent implements OnInit {
    supplier  = input<SupplierDto | null>(null);
    saved     = output<void>();
    cancelled = output<void>();

    private fb          = inject(FormBuilder);
    private supplierSvc = inject(SupplierService);
    private toast       = inject(ToastService);

    saving = signal(false);

    form = this.fb.group({
        companyName:   ['', Validators.required],
        contactPerson: [''],
        phone:         [''],
        email:         ['', Validators.email],
        address:       [''],
        isActive:      [true]
    });

    ngOnInit(): void {
        const s = this.supplier();
        if (s) {
            this.form.patchValue({
                companyName:   s.companyName,
                contactPerson: s.contactPerson ?? '',
                phone:         s.phone ?? '',
                email:         s.email ?? '',
                address:       s.address ?? '',
                isActive:      s.isActive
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
        const s = this.supplier();

        const dto: CreateSupplierDto = {
            companyName:   v.companyName!,
            contactPerson: v.contactPerson || undefined,
            phone:         v.phone || undefined,
            email:         v.email || undefined,
            address:       v.address || undefined,
            isActive:      !!v.isActive
        };

        const req = s
            ? this.supplierSvc.update(s.id, dto)
            : this.supplierSvc.create(dto);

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
