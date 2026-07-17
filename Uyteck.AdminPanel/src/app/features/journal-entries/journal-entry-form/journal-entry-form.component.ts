// ============================================================
// journal-entry-form.component.ts – Create a journal entry
// ============================================================
import { Component, inject, output, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { InputNumberModule } from 'primeng/inputnumber';
import { DatePickerModule } from 'primeng/datepicker';
import { TextareaModule } from 'primeng/textarea';
import { JournalEntryService } from '../services/journal-entry.service';
import { CreateJournalEntryDto } from '../models/journal-entry.models';
import { ToastService } from '@/app/core/services/toast.service';

@Component({
    selector: 'app-journal-entry-form',
    standalone: true,
    imports: [CommonModule, ReactiveFormsModule, ButtonModule, InputTextModule, InputNumberModule, DatePickerModule, TextareaModule],
    template: `
        <form [formGroup]="form" (ngSubmit)="onSubmit()" class="flex flex-col gap-4 pt-2">

            <div>
                <label class="block text-sm font-medium mb-1">Entry Date *</label>
                <p-datepicker formControlName="entryDate" dateFormat="yy-mm-dd" styleClass="w-full" [showIcon]="true" />
            </div>

            <div>
                <label class="block text-sm font-medium mb-1">Description *</label>
                <textarea pTextarea formControlName="description" rows="2" class="w-full"></textarea>
                @if (isInvalid('description')) {
                    <small class="text-red-500 text-xs">Description is required.</small>
                }
            </div>

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                    <label class="block text-sm font-medium mb-1">Debit Account *</label>
                    <input pInputText formControlName="debitAccountName" class="w-full" placeholder="e.g. Cash" />
                    @if (isInvalid('debitAccountName')) {
                        <small class="text-red-500 text-xs">Debit account is required.</small>
                    }
                </div>
                <div>
                    <label class="block text-sm font-medium mb-1">Credit Account *</label>
                    <input pInputText formControlName="creditAccountName" class="w-full" placeholder="e.g. Sales Revenue" />
                    @if (isInvalid('creditAccountName')) {
                        <small class="text-red-500 text-xs">Credit account is required.</small>
                    }
                </div>
            </div>

            <div>
                <label class="block text-sm font-medium mb-1">Amount *</label>
                <p-inputnumber formControlName="amount" mode="decimal" [minFractionDigits]="2" [maxFractionDigits]="2"
                               [min]="0" styleClass="w-full" inputStyleClass="w-full" />
                @if (isInvalid('amount')) {
                    <small class="text-red-500 text-xs">Amount is required.</small>
                }
            </div>

            <div class="flex justify-end gap-2 pt-2 border-t border-surface-200 dark:border-surface-700">
                <p-button label="Cancel" severity="secondary" [outlined]="true"
                          (onClick)="cancelled.emit()" [disabled]="saving()" />
                <p-button type="submit" label="Create" icon="pi pi-check" [loading]="saving()" />
            </div>

        </form>
    `
})
export class JournalEntryFormComponent {
    saved     = output<void>();
    cancelled = output<void>();

    private fb         = inject(FormBuilder);
    private journalSvc = inject(JournalEntryService);
    private toast      = inject(ToastService);

    saving = signal(false);

    form = this.fb.group({
        entryDate:         [new Date(), Validators.required],
        description:       ['', Validators.required],
        debitAccountName:  ['', Validators.required],
        creditAccountName: ['', Validators.required],
        amount:            [0, [Validators.required, Validators.min(0.01)]]
    });

    isInvalid(field: string): boolean {
        const c = this.form.get(field);
        return !!(c?.invalid && (c.dirty || c.touched));
    }

    onSubmit(): void {
        if (this.form.invalid) { this.form.markAllAsTouched(); return; }
        this.saving.set(true);
        const v = this.form.value;

        const dto: CreateJournalEntryDto = {
            entryDate:         (v.entryDate as Date).toISOString(),
            description:       v.description!,
            debitAccountName:  v.debitAccountName!,
            creditAccountName: v.creditAccountName!,
            amount:            v.amount!
        };

        this.journalSvc.create(dto).subscribe({
            next: res => {
                if (res.success) this.saved.emit();
                else this.toast.error(res.message);
                this.saving.set(false);
            },
            error: () => { this.toast.error('Operation failed.'); this.saving.set(false); }
        });
    }
}
