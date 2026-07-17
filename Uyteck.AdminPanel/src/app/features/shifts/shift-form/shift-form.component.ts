// ============================================================
// shift-form.component.ts – Create / Edit shift
// ============================================================
import { Component, inject, input, output, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { DatePickerModule } from 'primeng/datepicker';
import { CheckboxModule } from 'primeng/checkbox';
import { ShiftService } from '../services/shift.service';
import { ShiftDto, CreateShiftDto } from '../models/shift.models';
import { BranchService } from '@/app/features/branches/services/branch.service';
import { BranchDto } from '@/app/features/branches/models/branch.models';
import { ToastService } from '@/app/core/services/toast.service';

function toTimeSpan(d: Date | null): string {
    if (!d) return '00:00:00';
    const h = String(d.getHours()).padStart(2, '0');
    const m = String(d.getMinutes()).padStart(2, '0');
    return `${h}:${m}:00`;
}

function fromTimeSpan(t: string): Date {
    const [h, m] = t.split(':').map(Number);
    const d = new Date();
    d.setHours(h ?? 0, m ?? 0, 0, 0);
    return d;
}

@Component({
    selector: 'app-shift-form',
    standalone: true,
    imports: [CommonModule, ReactiveFormsModule, ButtonModule, InputTextModule, SelectModule, DatePickerModule, CheckboxModule],
    template: `
        <form [formGroup]="form" (ngSubmit)="onSubmit()" class="flex flex-col gap-4 pt-2">

            <div>
                <label class="block text-sm font-medium mb-1">Shift Name *</label>
                <input pInputText formControlName="name" class="w-full" placeholder="e.g. Morning Shift" />
                @if (isInvalid('name')) {
                    <small class="text-red-500 text-xs">Shift name is required.</small>
                }
            </div>

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                    <label class="block text-sm font-medium mb-1">Start Time *</label>
                    <p-datepicker formControlName="startTime" [timeOnly]="true" hourFormat="24" styleClass="w-full" [showIcon]="true" />
                </div>
                <div>
                    <label class="block text-sm font-medium mb-1">End Time *</label>
                    <p-datepicker formControlName="endTime" [timeOnly]="true" hourFormat="24" styleClass="w-full" [showIcon]="true" />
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
                <p-button type="submit" [label]="shift() ? 'Update' : 'Create'"
                          icon="pi pi-check" [loading]="saving()" />
            </div>

        </form>
    `
})
export class ShiftFormComponent implements OnInit {
    shift     = input<ShiftDto | null>(null);
    saved     = output<void>();
    cancelled = output<void>();

    private fb        = inject(FormBuilder);
    private shiftSvc  = inject(ShiftService);
    private branchSvc = inject(BranchService);
    private toast     = inject(ToastService);

    saving = signal(false);
    branchOptions = signal<BranchDto[]>([]);

    form = this.fb.group({
        name:      ['', Validators.required],
        startTime: [fromTimeSpan('09:00:00'), Validators.required],
        endTime:   [fromTimeSpan('17:00:00'), Validators.required],
        branchId:  [null as number | null],
        isActive:  [true]
    });

    ngOnInit(): void {
        this.loadBranches();

        const s = this.shift();
        if (s) {
            this.form.patchValue({
                name:      s.name,
                startTime: fromTimeSpan(s.startTime),
                endTime:   fromTimeSpan(s.endTime),
                branchId:  s.branchId,
                isActive:  s.isActive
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
        const s = this.shift();

        const dto: CreateShiftDto = {
            name:      v.name!,
            startTime: toTimeSpan(v.startTime as Date),
            endTime:   toTimeSpan(v.endTime as Date),
            branchId:  v.branchId ?? null,
            isActive:  !!v.isActive
        };

        const req = s ? this.shiftSvc.update(s.id, dto) : this.shiftSvc.create(dto);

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
