// ============================================================
// customer-form.component.ts – Create / Edit customer
// ============================================================
import { Component, inject, input, output, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { TextareaModule } from 'primeng/textarea';
import { SelectModule } from 'primeng/select';
import { CheckboxModule } from 'primeng/checkbox';
import { DatePickerModule } from 'primeng/datepicker';
import { CustomerService } from '../services/customer.service';
import { CustomerDto, CreateCustomerDto } from '../models/customer.models';
import { MembershipLevelService } from '@/app/features/membership-levels/services/membership-level.service';
import { MembershipLevelDto } from '@/app/features/membership-levels/models/membership-level.models';
import { ToastService } from '@/app/core/services/toast.service';

@Component({
    selector: 'app-customer-form',
    standalone: true,
    imports: [
        CommonModule, ReactiveFormsModule, ButtonModule, InputTextModule,
        TextareaModule, SelectModule, CheckboxModule, DatePickerModule
    ],
    template: `
        <form [formGroup]="form" (ngSubmit)="onSubmit()" class="flex flex-col gap-4 pt-2">

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                    <label class="block text-sm font-medium mb-1">Name *</label>
                    <input pInputText formControlName="name" class="w-full" placeholder="Customer name" />
                    @if (isInvalid('name')) {
                        <small class="text-red-500 text-xs">Name is required.</small>
                    }
                </div>
                <div>
                    <label class="block text-sm font-medium mb-1">Phone *</label>
                    <input pInputText formControlName="phone" class="w-full" placeholder="Phone number" />
                    @if (isInvalid('phone')) {
                        <small class="text-red-500 text-xs">Phone is required.</small>
                    }
                </div>
            </div>

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                    <label class="block text-sm font-medium mb-1">Email</label>
                    <input pInputText formControlName="email" type="email" class="w-full" placeholder="Email address" />
                    @if (isInvalid('email')) {
                        <small class="text-red-500 text-xs">Valid email required.</small>
                    }
                </div>
                <div>
                    <label class="block text-sm font-medium mb-1">Membership Level</label>
                    <p-select
                        formControlName="membershipLevelId"
                        [options]="levelOptions()"
                        optionLabel="name"
                        optionValue="id"
                        placeholder="Auto (based on points)"
                        [showClear]="true"
                        styleClass="w-full"
                    />
                </div>
            </div>

            <div>
                <label class="block text-sm font-medium mb-1">Address</label>
                <textarea pTextarea formControlName="address" rows="2" class="w-full" placeholder="Address"></textarea>
            </div>

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                    <label class="block text-sm font-medium mb-1">Birthday</label>
                    <p-datepicker formControlName="birthday" dateFormat="dd M yy" styleClass="w-full"
                                  [showIcon]="true" appendTo="body" [showClear]="true" />
                </div>
                <div>
                    <label class="block text-sm font-medium mb-1">Anniversary</label>
                    <p-datepicker formControlName="anniversary" dateFormat="dd M yy" styleClass="w-full"
                                  [showIcon]="true" appendTo="body" [showClear]="true" />
                </div>
            </div>

            <div class="flex items-center gap-2">
                <p-checkbox formControlName="isActive" binary id="isActive" />
                <label for="isActive" class="text-sm cursor-pointer">Active</label>
            </div>

            <div class="flex justify-end gap-2 pt-2 border-t border-surface-200 dark:border-surface-700">
                <p-button label="Cancel" severity="secondary" [outlined]="true"
                          (onClick)="cancelled.emit()" [disabled]="saving()" />
                <p-button type="submit" [label]="customer() ? 'Update' : 'Create'"
                          icon="pi pi-check" [loading]="saving()" />
            </div>

        </form>
    `
})
export class CustomerFormComponent implements OnInit {
    customer  = input<CustomerDto | null>(null);
    saved     = output<void>();
    cancelled = output<void>();

    private fb          = inject(FormBuilder);
    private customerSvc = inject(CustomerService);
    private levelSvc     = inject(MembershipLevelService);
    private toast        = inject(ToastService);

    saving = signal(false);
    levelOptions = signal<MembershipLevelDto[]>([]);

    form = this.fb.group({
        name:              ['', Validators.required],
        phone:             ['', Validators.required],
        email:             ['', Validators.email],
        address:           [''],
        birthday:          [null as Date | null],
        anniversary:       [null as Date | null],
        membershipLevelId: [null as number | null],
        isActive:          [true]
    });

    ngOnInit(): void {
        this.loadLevels();

        const c = this.customer();
        if (c) {
            this.form.patchValue({
                name:              c.name,
                phone:             c.phone,
                email:             c.email ?? '',
                address:           c.address ?? '',
                birthday:          c.birthday ? new Date(c.birthday) : null,
                anniversary:       c.anniversary ? new Date(c.anniversary) : null,
                membershipLevelId: c.membershipLevelId,
                isActive:          c.isActive
            });
        }
    }

    private loadLevels(): void {
        this.levelSvc.getAll().subscribe({
            next: res => { if (res.success) this.levelOptions.set(res.data); }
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
        const c = this.customer();

        const birthday    = v.birthday as Date | null;
        const anniversary = v.anniversary as Date | null;

        const dto: CreateCustomerDto = {
            name:              v.name!,
            phone:             v.phone!,
            email:             v.email || undefined,
            address:           v.address || undefined,
            birthday:          birthday ? birthday.toISOString() : null,
            anniversary:       anniversary ? anniversary.toISOString() : null,
            membershipLevelId: v.membershipLevelId ?? null,
            isActive:          !!v.isActive
        };

        const req = c
            ? this.customerSvc.update(c.id, dto)
            : this.customerSvc.create(dto);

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
