// ============================================================
// shift-assignment.component.ts – Assign an employee to a shift on a date
// ============================================================
import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { SelectModule } from 'primeng/select';
import { DatePickerModule } from 'primeng/datepicker';
import { TableModule } from 'primeng/table';
import { output } from '@angular/core';
import { ShiftService } from '../services/shift.service';
import { ShiftDto, ShiftAssignmentDto } from '../models/shift.models';
import { EmployeeService } from '@/app/features/employees/services/employee.service';
import { ToastService } from '@/app/core/services/toast.service';

@Component({
    selector: 'app-shift-assignment',
    standalone: true,
    imports: [CommonModule, ReactiveFormsModule, ButtonModule, SelectModule, DatePickerModule, TableModule],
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
                <label class="block text-sm font-medium mb-1">Shift *</label>
                <p-select
                    formControlName="shiftId"
                    [options]="shifts()"
                    optionLabel="name"
                    optionValue="id"
                    placeholder="Select shift"
                    [filter]="true"
                    filterBy="name"
                    styleClass="w-full"
                />
                @if (isInvalid('shiftId')) {
                    <small class="text-red-500 text-xs">Shift is required.</small>
                }
            </div>

            <div>
                <label class="block text-sm font-medium mb-1">Date *</label>
                <p-datepicker formControlName="date" dateFormat="yy-mm-dd" styleClass="w-full" [showIcon]="true" />
            </div>

            <div class="flex justify-end gap-2 pt-2 border-t border-surface-200 dark:border-surface-700">
                <p-button label="Close" severity="secondary" [outlined]="true"
                          (onClick)="cancelled.emit()" [disabled]="saving()" />
                <p-button type="submit" label="Assign" icon="pi pi-check" [loading]="saving()" />
            </div>
        </form>

        <div class="mt-5 pt-3 border-t border-surface-200 dark:border-surface-700">
            <h4 class="text-sm font-semibold mb-2">Recent Assignments</h4>
            <p-table [value]="assignments()" [rows]="5" styleClass="p-datatable-sm" [loading]="loadingAssignments()">
                <ng-template pTemplate="header">
                    <tr>
                        <th>Employee</th>
                        <th>Shift</th>
                        <th>Date</th>
                        <th style="width:3rem"></th>
                    </tr>
                </ng-template>
                <ng-template pTemplate="body" let-row>
                    <tr>
                        <td>{{ row.employeeName }} ({{ row.employeeCode }})</td>
                        <td>{{ row.shiftName }}</td>
                        <td>{{ row.date | date:'yyyy-MM-dd' }}</td>
                        <td>
                            <p-button icon="pi pi-trash" severity="danger" [text]="true" size="small"
                                      (onClick)="remove(row)" />
                        </td>
                    </tr>
                </ng-template>
                <ng-template pTemplate="emptymessage">
                    <tr><td colspan="4" class="text-center text-muted-color">No assignments yet.</td></tr>
                </ng-template>
            </p-table>
        </div>
    `
})
export class ShiftAssignmentComponent implements OnInit {
    cancelled = output<void>();

    private fb          = inject(FormBuilder);
    private shiftSvc     = inject(ShiftService);
    private employeeSvc  = inject(EmployeeService);
    private toast        = inject(ToastService);

    saving = signal(false);
    loadingAssignments = signal(false);
    shifts = signal<ShiftDto[]>([]);
    employeeOptions = signal<{ id: number; label: string }[]>([]);
    assignments = signal<ShiftAssignmentDto[]>([]);

    form = this.fb.group({
        employeeProfileId: [null as number | null, Validators.required],
        shiftId:           [null as number | null, Validators.required],
        date:              [new Date(), Validators.required]
    });

    ngOnInit(): void {
        this.loadShifts();
        this.loadEmployees();
        this.loadAssignments();
    }

    private loadShifts(): void {
        this.shiftSvc.getAll().subscribe({ next: res => { if (res.success) this.shifts.set(res.data); } });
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

    private loadAssignments(): void {
        this.loadingAssignments.set(true);
        this.shiftSvc.getAssignments({}).subscribe({
            next: res => {
                if (res.success) this.assignments.set(res.data);
                this.loadingAssignments.set(false);
            },
            error: () => this.loadingAssignments.set(false)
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

        this.shiftSvc.assign({
            employeeProfileId: v.employeeProfileId!,
            shiftId:           v.shiftId!,
            date:              (v.date as Date).toISOString()
        }).subscribe({
            next: res => {
                if (res.success) {
                    this.toast.success('Employee assigned to shift.');
                    this.loadAssignments();
                } else {
                    this.toast.error(res.message);
                }
                this.saving.set(false);
            },
            error: () => { this.toast.error('Assignment failed.'); this.saving.set(false); }
        });
    }

    remove(row: ShiftAssignmentDto): void {
        this.shiftSvc.removeAssignment(row.id).subscribe({
            next: res => {
                if (res.success) { this.toast.success('Assignment removed.'); this.loadAssignments(); }
                else this.toast.error(res.message);
            },
            error: () => this.toast.error('Remove failed.')
        });
    }
}
