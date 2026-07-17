// ============================================================
// delivery-staff-form.component.ts – Create / Edit delivery person
// ============================================================
import { Component, inject, input, output, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { CheckboxModule } from 'primeng/checkbox';
import { DeliveryStaffService } from '../services/delivery-staff.service';
import { DeliveryPersonDto, CreateDeliveryPersonDto } from '../models/delivery-staff.models';
import { BranchService } from '@/app/features/branches/services/branch.service';
import { BranchDto } from '@/app/features/branches/models/branch.models';
import { ToastService } from '@/app/core/services/toast.service';

@Component({
    selector: 'app-delivery-staff-form',
    standalone: true,
    imports: [CommonModule, ReactiveFormsModule, ButtonModule, InputTextModule, SelectModule, CheckboxModule],
    template: `
        <form [formGroup]="form" (ngSubmit)="onSubmit()" class="flex flex-col gap-4 pt-2">

            <div>
                <label class="block text-sm font-medium mb-1">Name *</label>
                <input pInputText formControlName="name" class="w-full" placeholder="e.g. Kamal Hossain" />
                @if (isInvalid('name')) {
                    <small class="text-red-500 text-xs">Name is required.</small>
                }
            </div>

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                    <label class="block text-sm font-medium mb-1">Phone *</label>
                    <input pInputText formControlName="phone" class="w-full" placeholder="Phone number" />
                    @if (isInvalid('phone')) {
                        <small class="text-red-500 text-xs">Phone is required.</small>
                    }
                </div>
                <div>
                    <label class="block text-sm font-medium mb-1">Email</label>
                    <input pInputText formControlName="email" type="email" class="w-full" placeholder="Email address" />
                    @if (isInvalid('email')) {
                        <small class="text-red-500 text-xs">Valid email required.</small>
                    }
                </div>
            </div>

            <div>
                <label class="block text-sm font-medium mb-1">Vehicle Info</label>
                <input pInputText formControlName="vehicleInfo" class="w-full" placeholder="e.g. Motorcycle - DHK-1234" />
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
                <p-button type="submit" [label]="deliveryPerson() ? 'Update' : 'Create'"
                          icon="pi pi-check" [loading]="saving()" />
            </div>

        </form>
    `
})
export class DeliveryStaffFormComponent implements OnInit {
    deliveryPerson = input<DeliveryPersonDto | null>(null);
    saved          = output<void>();
    cancelled      = output<void>();

    private fb               = inject(FormBuilder);
    private deliveryStaffSvc = inject(DeliveryStaffService);
    private branchSvc        = inject(BranchService);
    private toast            = inject(ToastService);

    saving = signal(false);
    branchOptions = signal<BranchDto[]>([]);

    form = this.fb.group({
        name:        ['', Validators.required],
        phone:       ['', Validators.required],
        email:       ['', Validators.email],
        vehicleInfo: [''],
        branchId:    [null as number | null, Validators.required],
        isActive:    [true]
    });

    ngOnInit(): void {
        this.loadBranches();

        const p = this.deliveryPerson();
        if (p) {
            this.form.patchValue({
                name:        p.name,
                phone:       p.phone,
                email:       p.email ?? '',
                vehicleInfo: p.vehicleInfo ?? '',
                branchId:    p.branchId,
                isActive:    p.isActive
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
        const p = this.deliveryPerson();

        const dto: CreateDeliveryPersonDto = {
            name:        v.name!,
            phone:       v.phone!,
            email:       v.email || undefined,
            vehicleInfo: v.vehicleInfo || undefined,
            branchId:    v.branchId!,
            isActive:    !!v.isActive
        };

        const req = p
            ? this.deliveryStaffSvc.update(p.id, dto)
            : this.deliveryStaffSvc.create(dto);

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
