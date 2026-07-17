// ============================================================
// coupon-form.component.ts – Create / Edit coupon
// ============================================================
import { Component, inject, input, output, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { TextareaModule } from 'primeng/textarea';
import { InputNumberModule } from 'primeng/inputnumber';
import { SelectModule } from 'primeng/select';
import { CheckboxModule } from 'primeng/checkbox';
import { DatePickerModule } from 'primeng/datepicker';
import { CouponService } from '../services/coupon.service';
import { CouponDto, CreateCouponDto, DiscountTypeValue, PromotionTypeValue } from '../models/coupon.models';
import { BranchService } from '@/app/features/branches/services/branch.service';
import { BranchDto } from '@/app/features/branches/models/branch.models';
import { ToastService } from '@/app/core/services/toast.service';

@Component({
    selector: 'app-coupon-form',
    standalone: true,
    imports: [
        CommonModule, ReactiveFormsModule, ButtonModule, InputTextModule, TextareaModule,
        InputNumberModule, SelectModule, CheckboxModule, DatePickerModule
    ],
    template: `
        <form [formGroup]="form" (ngSubmit)="onSubmit()" class="flex flex-col gap-4 pt-2">

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                    <label class="block text-sm font-medium mb-1">Code *</label>
                    <input pInputText formControlName="code" class="w-full uppercase" placeholder="e.g. WELCOME10" />
                    @if (isInvalid('code')) {
                        <small class="text-red-500 text-xs">Code is required.</small>
                    }
                </div>
                <div>
                    <label class="block text-sm font-medium mb-1">Promotion Type</label>
                    <p-select
                        formControlName="promotionType"
                        [options]="promotionTypeOptions"
                        optionLabel="label"
                        optionValue="value"
                        styleClass="w-full"
                    />
                </div>
            </div>

            <div>
                <label class="block text-sm font-medium mb-1">Description</label>
                <textarea pTextarea formControlName="description" rows="2" class="w-full" placeholder="Optional description"></textarea>
            </div>

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                    <label class="block text-sm font-medium mb-1">Discount Type *</label>
                    <p-select
                        formControlName="discountType"
                        [options]="discountTypeOptions"
                        optionLabel="label"
                        optionValue="value"
                        styleClass="w-full"
                    />
                </div>
                <div>
                    <label class="block text-sm font-medium mb-1">Discount Value *</label>
                    <p-inputnumber formControlName="discountValue" mode="decimal" [minFractionDigits]="2" [maxFractionDigits]="2"
                                   [min]="0" styleClass="w-full" inputStyleClass="w-full" />
                    @if (isInvalid('discountValue')) {
                        <small class="text-red-500 text-xs">Discount value must be greater than zero.</small>
                    }
                </div>
            </div>

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                    <label class="block text-sm font-medium mb-1">Min Order Amount</label>
                    <p-inputnumber formControlName="minOrderAmount" mode="decimal" [minFractionDigits]="2" [maxFractionDigits]="2"
                                   [min]="0" styleClass="w-full" inputStyleClass="w-full" placeholder="No minimum" />
                </div>
                <div>
                    <label class="block text-sm font-medium mb-1">Max Discount Amount</label>
                    <p-inputnumber formControlName="maxDiscountAmount" mode="decimal" [minFractionDigits]="2" [maxFractionDigits]="2"
                                   [min]="0" styleClass="w-full" inputStyleClass="w-full" placeholder="No cap" />
                </div>
            </div>

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                    <label class="block text-sm font-medium mb-1">Start Date *</label>
                    <p-datepicker formControlName="startDate" dateFormat="dd M yy" styleClass="w-full"
                                  [showIcon]="true" appendTo="body" />
                    @if (isInvalid('startDate')) {
                        <small class="text-red-500 text-xs">Start date is required.</small>
                    }
                </div>
                <div>
                    <label class="block text-sm font-medium mb-1">End Date *</label>
                    <p-datepicker formControlName="endDate" dateFormat="dd M yy" styleClass="w-full"
                                  [showIcon]="true" appendTo="body" />
                    @if (isInvalid('endDate')) {
                        <small class="text-red-500 text-xs">End date is required.</small>
                    }
                </div>
            </div>

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                    <label class="block text-sm font-medium mb-1">Usage Limit (total)</label>
                    <p-inputnumber formControlName="usageLimit" [min]="1" styleClass="w-full" inputStyleClass="w-full" placeholder="Unlimited" />
                </div>
                <div>
                    <label class="block text-sm font-medium mb-1">Usage Limit / Customer</label>
                    <p-inputnumber formControlName="usageLimitPerCustomer" [min]="1" styleClass="w-full" inputStyleClass="w-full" placeholder="Unlimited" />
                </div>
            </div>

            <div>
                <label class="block text-sm font-medium mb-1">Branch</label>
                <p-select
                    formControlName="branchId"
                    [options]="branchOptions()"
                    optionLabel="name"
                    optionValue="id"
                    placeholder="All branches"
                    [showClear]="true"
                    [filter]="true"
                    filterBy="name"
                    styleClass="w-full"
                />
            </div>

            <div class="flex items-center gap-2">
                <p-checkbox formControlName="isActive" binary id="isActive" />
                <label for="isActive" class="text-sm cursor-pointer">Active</label>
            </div>

            <div class="flex justify-end gap-2 pt-2 border-t border-surface-200 dark:border-surface-700">
                <p-button label="Cancel" severity="secondary" [outlined]="true"
                          (onClick)="cancelled.emit()" [disabled]="saving()" />
                <p-button type="submit" [label]="coupon() ? 'Update' : 'Create'"
                          icon="pi pi-check" [loading]="saving()" />
            </div>

        </form>
    `
})
export class CouponFormComponent implements OnInit {
    coupon    = input<CouponDto | null>(null);
    saved     = output<void>();
    cancelled = output<void>();

    private fb        = inject(FormBuilder);
    private couponSvc  = inject(CouponService);
    private branchSvc  = inject(BranchService);
    private toast      = inject(ToastService);

    saving = signal(false);
    branchOptions = signal<BranchDto[]>([]);

    readonly discountTypeOptions: { label: string; value: DiscountTypeValue }[] = [
        { label: 'Percent', value: 'PERCENT' },
        { label: 'Fixed Amount', value: 'FIXED' }
    ];

    readonly promotionTypeOptions: { label: string; value: PromotionTypeValue }[] = [
        { label: 'Standard', value: 'STANDARD' },
        { label: 'BOGO (Buy One Get One)', value: 'BOGO' },
        { label: 'Happy Hour', value: 'HAPPY_HOUR' },
        { label: 'Festival', value: 'FESTIVAL' }
    ];

    form = this.fb.group({
        code:                  ['', Validators.required],
        description:           [''],
        discountType:          ['PERCENT' as DiscountTypeValue, Validators.required],
        discountValue:         [0, [Validators.required, Validators.min(0.01)]],
        minOrderAmount:        [null as number | null],
        maxDiscountAmount:     [null as number | null],
        startDate:             [new Date(), Validators.required],
        endDate:               [new Date(), Validators.required],
        usageLimit:            [null as number | null],
        usageLimitPerCustomer: [null as number | null],
        promotionType:         ['STANDARD' as PromotionTypeValue, Validators.required],
        branchId:              [null as number | null],
        isActive:              [true]
    });

    ngOnInit(): void {
        this.loadBranches();

        const c = this.coupon();
        if (c) {
            this.form.patchValue({
                code:                  c.code,
                description:           c.description ?? '',
                discountType:          c.discountType,
                discountValue:         c.discountValue,
                minOrderAmount:        c.minOrderAmount,
                maxDiscountAmount:     c.maxDiscountAmount,
                startDate:             new Date(c.startDate),
                endDate:               new Date(c.endDate),
                usageLimit:            c.usageLimit,
                usageLimitPerCustomer: c.usageLimitPerCustomer,
                promotionType:         c.promotionType,
                branchId:              c.branchId,
                isActive:              c.isActive
            });
        }
    }

    private loadBranches(): void {
        this.branchSvc.getAll().subscribe({
            next: res => { if (res.success) this.branchOptions.set(res.data); }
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
        const c = this.coupon();

        const startDate = v.startDate as Date;
        const endDate   = v.endDate as Date;

        const dto: CreateCouponDto = {
            code:                  (v.code ?? '').toUpperCase(),
            description:           v.description || undefined,
            discountType:          v.discountType!,
            discountValue:         v.discountValue ?? 0,
            minOrderAmount:        v.minOrderAmount ?? null,
            maxDiscountAmount:     v.maxDiscountAmount ?? null,
            startDate:             startDate.toISOString(),
            endDate:               endDate.toISOString(),
            usageLimit:            v.usageLimit ?? null,
            usageLimitPerCustomer: v.usageLimitPerCustomer ?? null,
            promotionType:         v.promotionType!,
            branchId:              v.branchId ?? null,
            isActive:              !!v.isActive
        };

        const req = c
            ? this.couponSvc.update(c.id, dto)
            : this.couponSvc.create(dto);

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
