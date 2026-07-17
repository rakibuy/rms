// ============================================================
// expense-form.component.ts – Create / Edit expense
// ============================================================
import { Component, inject, input, output, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { InputNumberModule } from 'primeng/inputnumber';
import { SelectModule } from 'primeng/select';
import { DatePickerModule } from 'primeng/datepicker';
import { TextareaModule } from 'primeng/textarea';
import { CheckboxModule } from 'primeng/checkbox';
import { ExpenseService } from '../services/expense.service';
import { CreateExpenseDto, ExpenseDto, RECURRENCE_FREQUENCIES } from '../models/expense.models';
import { ExpenseCategoryService } from '@/app/features/expense-categories/services/expense-category.service';
import { ExpenseCategoryDto } from '@/app/features/expense-categories/models/expense-category.models';
import { BranchService } from '@/app/features/branches/services/branch.service';
import { BranchDto } from '@/app/features/branches/models/branch.models';
import { ToastService } from '@/app/core/services/toast.service';

@Component({
    selector: 'app-expense-form',
    standalone: true,
    imports: [
        CommonModule, ReactiveFormsModule, ButtonModule, InputNumberModule,
        SelectModule, DatePickerModule, TextareaModule, CheckboxModule
    ],
    template: `
        <form [formGroup]="form" (ngSubmit)="onSubmit()" class="flex flex-col gap-4 pt-2">

            <div>
                <label class="block text-sm font-medium mb-1">Category *</label>
                <p-select
                    formControlName="expenseCategoryId"
                    [options]="categoryOptions()"
                    optionLabel="name"
                    optionValue="id"
                    placeholder="Select a category"
                    [filter]="true"
                    filterBy="name"
                    styleClass="w-full"
                />
                @if (isInvalid('expenseCategoryId')) {
                    <small class="text-red-500 text-xs">Category is required.</small>
                }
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

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                    <label class="block text-sm font-medium mb-1">Amount *</label>
                    <p-inputnumber formControlName="amount" mode="decimal" [minFractionDigits]="2" [maxFractionDigits]="2"
                                   [min]="0" styleClass="w-full" inputStyleClass="w-full" />
                    @if (isInvalid('amount')) {
                        <small class="text-red-500 text-xs">Amount is required.</small>
                    }
                </div>
                <div>
                    <label class="block text-sm font-medium mb-1">Expense Date *</label>
                    <p-datepicker formControlName="expenseDate" dateFormat="yy-mm-dd" styleClass="w-full" [showIcon]="true" />
                </div>
            </div>

            <div>
                <label class="block text-sm font-medium mb-1">Description</label>
                <textarea pTextarea formControlName="description" rows="3" class="w-full"></textarea>
            </div>

            <div class="flex items-center gap-2">
                <p-checkbox formControlName="isRecurring" binary id="isRecurring" />
                <label for="isRecurring" class="text-sm cursor-pointer">Recurring expense</label>
            </div>

            @if (form.value.isRecurring) {
                <div>
                    <label class="block text-sm font-medium mb-1">Recurrence Frequency *</label>
                    <p-select
                        formControlName="recurrenceFrequency"
                        [options]="frequencies"
                        placeholder="Select frequency"
                        styleClass="w-full"
                    />
                    @if (isInvalid('recurrenceFrequency')) {
                        <small class="text-red-500 text-xs">Frequency is required for recurring expenses.</small>
                    }
                </div>
            }

            <div class="flex justify-end gap-2 pt-2 border-t border-surface-200 dark:border-surface-700">
                <p-button label="Cancel" severity="secondary" [outlined]="true"
                          (onClick)="cancelled.emit()" [disabled]="saving()" />
                <p-button type="submit" [label]="expense() ? 'Update' : 'Create'"
                          icon="pi pi-check" [loading]="saving()" />
            </div>

        </form>
    `
})
export class ExpenseFormComponent implements OnInit {
    expense   = input<ExpenseDto | null>(null);
    saved     = output<void>();
    cancelled = output<void>();

    private fb          = inject(FormBuilder);
    private expenseSvc  = inject(ExpenseService);
    private categorySvc = inject(ExpenseCategoryService);
    private branchSvc   = inject(BranchService);
    private toast       = inject(ToastService);

    saving = signal(false);
    categoryOptions = signal<ExpenseCategoryDto[]>([]);
    branchOptions   = signal<BranchDto[]>([]);
    readonly frequencies = [...RECURRENCE_FREQUENCIES];

    form = this.fb.group({
        expenseCategoryId:   [null as number | null, Validators.required],
        branchId:            [null as number | null, Validators.required],
        amount:              [0, [Validators.required, Validators.min(0.01)]],
        expenseDate:         [new Date(), Validators.required],
        description:         [''],
        isRecurring:         [false],
        recurrenceFrequency: [null as string | null]
    });

    ngOnInit(): void {
        this.loadCategories();
        this.loadBranches();

        this.form.get('isRecurring')!.valueChanges.subscribe(isRecurring => {
            const freqCtrl = this.form.get('recurrenceFrequency')!;
            if (isRecurring) {
                freqCtrl.setValidators([Validators.required]);
            } else {
                freqCtrl.clearValidators();
                freqCtrl.setValue(null);
            }
            freqCtrl.updateValueAndValidity();
        });

        const e = this.expense();
        if (e) {
            this.form.patchValue({
                expenseCategoryId:   e.expenseCategoryId,
                branchId:            e.branchId,
                amount:              e.amount,
                expenseDate:         new Date(e.expenseDate),
                description:         e.description ?? '',
                isRecurring:         e.isRecurring,
                recurrenceFrequency: e.recurrenceFrequency
            });
        }
    }

    private loadCategories(): void {
        this.categorySvc.getAll().subscribe({
            next: res => { if (res.success) this.categoryOptions.set(res.data.filter(c => c.isActive)); }
        });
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
        const e = this.expense();

        const dto: CreateExpenseDto = {
            expenseCategoryId:   v.expenseCategoryId!,
            branchId:            v.branchId!,
            amount:              v.amount!,
            description:         v.description || undefined,
            expenseDate:         (v.expenseDate as Date).toISOString(),
            isRecurring:         !!v.isRecurring,
            recurrenceFrequency: v.isRecurring ? (v.recurrenceFrequency ?? undefined) : undefined
        };

        const req = e
            ? this.expenseSvc.update(e.id, dto)
            : this.expenseSvc.create(dto);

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
