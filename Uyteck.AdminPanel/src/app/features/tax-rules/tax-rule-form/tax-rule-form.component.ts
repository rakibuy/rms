// ============================================================
// tax-rule-form.component.ts – Create / Edit tax rule
// ============================================================
import { Component, inject, input, output, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { InputNumberModule } from 'primeng/inputnumber';
import { SelectModule } from 'primeng/select';
import { CheckboxModule } from 'primeng/checkbox';
import { TaxRuleService } from '../services/tax-rule.service';
import { TaxRuleDto, CreateTaxRuleDto, TAX_RULE_TYPES } from '../models/tax-rule.models';
import { BranchService } from '@/app/features/branches/services/branch.service';
import { BranchDto } from '@/app/features/branches/models/branch.models';
import { ToastService } from '@/app/core/services/toast.service';

@Component({
    selector: 'app-tax-rule-form',
    standalone: true,
    imports: [CommonModule, ReactiveFormsModule, ButtonModule, InputTextModule, InputNumberModule, SelectModule, CheckboxModule],
    template: `
        <form [formGroup]="form" (ngSubmit)="onSubmit()" class="flex flex-col gap-4 pt-2">

            <div>
                <label class="block text-sm font-medium mb-1">Name *</label>
                <input pInputText formControlName="name" class="w-full" placeholder="e.g. Standard VAT" />
                @if (isInvalid('name')) {
                    <small class="text-red-500 text-xs">Name is required.</small>
                }
            </div>

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                    <label class="block text-sm font-medium mb-1">Rule Type *</label>
                    <p-select
                        formControlName="ruleType"
                        [options]="ruleTypes"
                        placeholder="Select rule type"
                        [editable]="true"
                        styleClass="w-full"
                    />
                    @if (isInvalid('ruleType')) {
                        <small class="text-red-500 text-xs">Rule type is required.</small>
                    }
                </div>
                <div>
                    <label class="block text-sm font-medium mb-1">Rate (%) *</label>
                    <p-inputnumber formControlName="ratePercent" mode="decimal" [minFractionDigits]="2" [maxFractionDigits]="2"
                                   [min]="0" [max]="100" styleClass="w-full" inputStyleClass="w-full" />
                    @if (isInvalid('ratePercent')) {
                        <small class="text-red-500 text-xs">Rate is required.</small>
                    }
                </div>
            </div>

            <div>
                <label class="block text-sm font-medium mb-1">Branch</label>
                <p-select
                    formControlName="branchId"
                    [options]="branchOptions()"
                    optionLabel="name"
                    optionValue="id"
                    placeholder="All Branches"
                    [showClear]="true"
                    [filter]="true"
                    filterBy="name"
                    styleClass="w-full"
                />
            </div>

            <div class="flex items-center gap-4">
                <div class="flex items-center gap-2">
                    <p-checkbox formControlName="isDefault" binary id="isDefault" />
                    <label for="isDefault" class="text-sm cursor-pointer">Default rule</label>
                </div>
                <div class="flex items-center gap-2">
                    <p-checkbox formControlName="isActive" binary id="isActive" />
                    <label for="isActive" class="text-sm cursor-pointer">Active</label>
                </div>
            </div>

            <div class="flex justify-end gap-2 pt-2 border-t border-surface-200 dark:border-surface-700">
                <p-button label="Cancel" severity="secondary" [outlined]="true"
                          (onClick)="cancelled.emit()" [disabled]="saving()" />
                <p-button type="submit" [label]="taxRule() ? 'Update' : 'Create'"
                          icon="pi pi-check" [loading]="saving()" />
            </div>

        </form>
    `
})
export class TaxRuleFormComponent implements OnInit {
    taxRule   = input<TaxRuleDto | null>(null);
    saved     = output<void>();
    cancelled = output<void>();

    private fb         = inject(FormBuilder);
    private taxRuleSvc = inject(TaxRuleService);
    private branchSvc  = inject(BranchService);
    private toast      = inject(ToastService);

    saving = signal(false);
    branchOptions = signal<BranchDto[]>([]);
    readonly ruleTypes = [...TAX_RULE_TYPES];

    form = this.fb.group({
        name:        ['', Validators.required],
        ruleType:    ['VAT', Validators.required],
        ratePercent: [0, [Validators.required, Validators.min(0)]],
        branchId:    [null as number | null],
        isDefault:   [false],
        isActive:    [true]
    });

    ngOnInit(): void {
        this.loadBranches();

        const t = this.taxRule();
        if (t) {
            this.form.patchValue({
                name:        t.name,
                ruleType:    t.ruleType,
                ratePercent: t.ratePercent,
                branchId:    t.branchId,
                isDefault:   t.isDefault,
                isActive:    t.isActive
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
        const t = this.taxRule();

        const dto: CreateTaxRuleDto = {
            name:        v.name!,
            ruleType:    v.ruleType!,
            ratePercent: v.ratePercent!,
            branchId:    v.branchId ?? null,
            isDefault:   !!v.isDefault,
            isActive:    !!v.isActive
        };

        const req = t
            ? this.taxRuleSvc.update(t.id, dto)
            : this.taxRuleSvc.create(dto);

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
