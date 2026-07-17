// ============================================================
// payroll-generate.component.ts – Generate payroll for a month/year/branch
// ============================================================
import { Component, inject, output, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { SelectModule } from 'primeng/select';
import { InputNumberModule } from 'primeng/inputnumber';
import { PayrollService } from '../services/payroll.service';
import { GeneratePayrollDto } from '../models/payroll.models';
import { BranchService } from '@/app/features/branches/services/branch.service';
import { BranchDto } from '@/app/features/branches/models/branch.models';
import { ToastService } from '@/app/core/services/toast.service';

const MONTHS = [
    { label: 'January', value: 1 }, { label: 'February', value: 2 }, { label: 'March', value: 3 },
    { label: 'April', value: 4 }, { label: 'May', value: 5 }, { label: 'June', value: 6 },
    { label: 'July', value: 7 }, { label: 'August', value: 8 }, { label: 'September', value: 9 },
    { label: 'October', value: 10 }, { label: 'November', value: 11 }, { label: 'December', value: 12 }
];

@Component({
    selector: 'app-payroll-generate',
    standalone: true,
    imports: [CommonModule, ReactiveFormsModule, ButtonModule, SelectModule, InputNumberModule],
    template: `
        <form [formGroup]="form" (ngSubmit)="onSubmit()" class="flex flex-col gap-4 pt-2">

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                    <label class="block text-sm font-medium mb-1">Month *</label>
                    <p-select
                        formControlName="month"
                        [options]="months"
                        optionLabel="label"
                        optionValue="value"
                        placeholder="Select month"
                        styleClass="w-full"
                    />
                </div>
                <div>
                    <label class="block text-sm font-medium mb-1">Year *</label>
                    <p-inputNumber formControlName="year" [useGrouping]="false" class="w-full" styleClass="w-full" />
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

            <div class="flex justify-end gap-2 pt-2 border-t border-surface-200 dark:border-surface-700">
                <p-button label="Cancel" severity="secondary" [outlined]="true"
                          (onClick)="cancelled.emit()" [disabled]="saving()" />
                <p-button type="submit" label="Generate" icon="pi pi-cog" [loading]="saving()" />
            </div>

        </form>
    `
})
export class PayrollGenerateComponent implements OnInit {
    saved     = output<void>();
    cancelled = output<void>();

    private fb          = inject(FormBuilder);
    private payrollSvc  = inject(PayrollService);
    private branchSvc   = inject(BranchService);
    private toast       = inject(ToastService);

    saving = signal(false);
    branchOptions = signal<BranchDto[]>([]);
    readonly months = MONTHS;

    form = this.fb.group({
        month:     [new Date().getMonth() + 1, Validators.required],
        year:      [new Date().getFullYear(), Validators.required],
        branchId:  [null as number | null]
    });

    ngOnInit(): void {
        this.branchSvc.getAll().subscribe({ next: res => { if (res.success) this.branchOptions.set(res.data); } });
    }

    onSubmit(): void {
        if (this.form.invalid) { this.form.markAllAsTouched(); return; }
        this.saving.set(true);
        const v = this.form.value;

        const dto: GeneratePayrollDto = {
            month:    v.month!,
            year:     v.year!,
            branchId: v.branchId ?? null
        };

        this.payrollSvc.generate(dto).subscribe({
            next: res => {
                if (res.success) {
                    this.toast.success(res.message);
                    this.saved.emit();
                } else {
                    this.toast.error(res.message);
                }
                this.saving.set(false);
            },
            error: () => { this.toast.error('Payroll generation failed.'); this.saving.set(false); }
        });
    }
}
