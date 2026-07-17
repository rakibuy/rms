// ============================================================
// leave-request-form.component.ts – Create a leave request
// ============================================================
import { Component, inject, output, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { SelectModule } from 'primeng/select';
import { DatePickerModule } from 'primeng/datepicker';
import { TextareaModule } from 'primeng/textarea';
import { LeaveRequestService } from '../services/leave-request.service';
import { CreateLeaveRequestDto, LEAVE_TYPES } from '../models/leave-request.models';
import { EmployeeService } from '@/app/features/employees/services/employee.service';
import { ToastService } from '@/app/core/services/toast.service';

@Component({
    selector: 'app-leave-request-form',
    standalone: true,
    imports: [CommonModule, ReactiveFormsModule, ButtonModule, SelectModule, DatePickerModule, TextareaModule],
    template: `
        <form [formGroup]="form" (ngSubmit)="onSubmit()" class="flex flex-col gap-4 pt-2">

            <div>
                <label class="block text-sm font-medium mb-1">Employee *</label>
                <p-select
                    formControlName="employeeProfileId"
                    [options]="employeeOptions()"
                    optionLabel="label"
                    optionValue="id"
                    placeholder="Select employee"
                    [filter]="true"
                    filterBy="label"
                    styleClass="w-full"
                />
                @if (isInvalid('employeeProfileId')) {
                    <small class="text-red-500 text-xs">Employee is required.</small>
                }
            </div>

            <div>
                <label class="block text-sm font-medium mb-1">Leave Type *</label>
                <p-select
                    formControlName="leaveType"
                    [options]="leaveTypes"
                    placeholder="Select leave type"
                    styleClass="w-full"
                />
                @if (isInvalid('leaveType')) {
                    <small class="text-red-500 text-xs">Leave type is required.</small>
                }
            </div>

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                    <label class="block text-sm font-medium mb-1">Start Date *</label>
                    <p-datepicker formControlName="startDate" dateFormat="yy-mm-dd" styleClass="w-full" [showIcon]="true" />
                </div>
                <div>
                    <label class="block text-sm font-medium mb-1">End Date *</label>
                    <p-datepicker formControlName="endDate" dateFormat="yy-mm-dd" styleClass="w-full" [showIcon]="true" />
                </div>
            </div>

            <div>
                <label class="block text-sm font-medium mb-1">Reason</label>
                <textarea pTextarea formControlName="reason" rows="3" class="w-full"></textarea>
            </div>

            <div class="flex justify-end gap-2 pt-2 border-t border-surface-200 dark:border-surface-700">
                <p-button label="Cancel" severity="secondary" [outlined]="true"
                          (onClick)="cancelled.emit()" [disabled]="saving()" />
                <p-button type="submit" label="Submit Request" icon="pi pi-check" [loading]="saving()" />
            </div>

        </form>
    `
})
export class LeaveRequestFormComponent implements OnInit {
    saved     = output<void>();
    cancelled = output<void>();

    private fb              = inject(FormBuilder);
    private leaveRequestSvc = inject(LeaveRequestService);
    private employeeSvc     = inject(EmployeeService);
    private toast           = inject(ToastService);

    saving = signal(false);
    employeeOptions = signal<{ id: number; label: string }[]>([]);
    readonly leaveTypes = [...LEAVE_TYPES];

    form = this.fb.group({
        employeeProfileId: [null as number | null, Validators.required],
        leaveType:         [null as string | null, Validators.required],
        startDate:         [new Date(), Validators.required],
        endDate:           [new Date(), Validators.required],
        reason:            ['']
    });

    ngOnInit(): void {
        this.loadEmployees();
    }

    private loadEmployees(): void {
        this.employeeSvc.getPaged({ page: 1, pageSize: 500, sortField: 'employeeCode', sortOrder: 1 }).subscribe({
            next: res => {
                if (res.success) {
                    this.employeeOptions.set(res.data.items.map(e => ({
                        id: e.id,
                        label: `${e.userFullName ?? e.username} (${e.employeeCode})`
                    })));
                }
            }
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

        const dto: CreateLeaveRequestDto = {
            employeeProfileId: v.employeeProfileId!,
            leaveType:         v.leaveType!,
            startDate:         (v.startDate as Date).toISOString(),
            endDate:           (v.endDate as Date).toISOString(),
            reason:            v.reason || undefined
        };

        this.leaveRequestSvc.create(dto).subscribe({
            next: res => {
                if (res.success) this.saved.emit();
                else this.toast.error(res.message);
                this.saving.set(false);
            },
            error: () => { this.toast.error('Operation failed.'); this.saving.set(false); }
        });
    }
}
