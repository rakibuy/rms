// ============================================================
// employee-form.component.ts – Create / Edit employee profile
// ============================================================
import { Component, inject, input, output, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { InputNumberModule } from 'primeng/inputnumber';
import { SelectModule } from 'primeng/select';
import { DatePickerModule } from 'primeng/datepicker';
import { CheckboxModule } from 'primeng/checkbox';
import { EmployeeService } from '../services/employee.service';
import { EmployeeProfileDto, CreateEmployeeProfileDto, UpdateEmployeeProfileDto } from '../models/employee.models';
import { BranchService } from '@/app/features/branches/services/branch.service';
import { BranchDto } from '@/app/features/branches/models/branch.models';
import { UserService } from '@/app/features/users/services/user.service';
import { UserDto } from '@/app/features/users/models/user.models';
import { ToastService } from '@/app/core/services/toast.service';

@Component({
    selector: 'app-employee-form',
    standalone: true,
    imports: [CommonModule, ReactiveFormsModule, ButtonModule, InputTextModule, InputNumberModule, SelectModule, DatePickerModule, CheckboxModule],
    template: `
        <form [formGroup]="form" (ngSubmit)="onSubmit()" class="flex flex-col gap-4 pt-2">

            @if (!employee()) {
                <div>
                    <label class="block text-sm font-medium mb-1">User Account *</label>
                    <p-select
                        formControlName="userId"
                        [options]="userOptions()"
                        optionLabel="label"
                        optionValue="id"
                        placeholder="Select a user without an employee profile"
                        [filter]="true"
                        filterBy="label"
                        styleClass="w-full"
                    />
                    @if (isInvalid('userId')) {
                        <small class="text-red-500 text-xs">A user must be selected.</small>
                    }
                </div>
            } @else {
                <div>
                    <label class="block text-sm font-medium mb-1">User Account</label>
                    <input pInputText class="w-full" [value]="employee()?.userFullName ?? employee()?.username" disabled />
                </div>
            }

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                    <label class="block text-sm font-medium mb-1">Employee Code</label>
                    <input pInputText class="w-full" [value]="employee()?.employeeCode ?? 'Auto-generated'" disabled />
                </div>
                <div>
                    <label class="block text-sm font-medium mb-1">Designation *</label>
                    <input pInputText formControlName="designation" class="w-full" placeholder="e.g. Head Chef" />
                    @if (isInvalid('designation')) {
                        <small class="text-red-500 text-xs">Designation is required.</small>
                    }
                </div>
            </div>

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                    <label class="block text-sm font-medium mb-1">Joining Date *</label>
                    <p-datepicker formControlName="joiningDate" dateFormat="yy-mm-dd" styleClass="w-full" [showIcon]="true" />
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
            </div>

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                    <label class="block text-sm font-medium mb-1">Basic Salary *</label>
                    <p-inputNumber formControlName="basicSalary" mode="decimal" [minFractionDigits]="2" class="w-full" styleClass="w-full" />
                    @if (isInvalid('basicSalary')) {
                        <small class="text-red-500 text-xs">Basic salary is required.</small>
                    }
                </div>
                <div>
                    <label class="block text-sm font-medium mb-1">Hourly Rate (overtime)</label>
                    <p-inputNumber formControlName="hourlyRate" mode="decimal" [minFractionDigits]="2" class="w-full" styleClass="w-full" />
                </div>
            </div>

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                    <label class="block text-sm font-medium mb-1">Emergency Contact Name</label>
                    <input pInputText formControlName="emergencyContactName" class="w-full" />
                </div>
                <div>
                    <label class="block text-sm font-medium mb-1">Emergency Contact Phone</label>
                    <input pInputText formControlName="emergencyContactPhone" class="w-full" />
                </div>
            </div>

            <div class="flex items-center gap-2">
                <p-checkbox formControlName="isActive" binary id="isActive" />
                <label for="isActive" class="text-sm cursor-pointer">Active</label>
            </div>

            <div class="flex justify-end gap-2 pt-2 border-t border-surface-200 dark:border-surface-700">
                <p-button label="Cancel" severity="secondary" [outlined]="true"
                          (onClick)="cancelled.emit()" [disabled]="saving()" />
                <p-button type="submit" [label]="employee() ? 'Update' : 'Create'"
                          icon="pi pi-check" [loading]="saving()" />
            </div>

        </form>
    `
})
export class EmployeeFormComponent implements OnInit {
    employee  = input<EmployeeProfileDto | null>(null);
    saved     = output<void>();
    cancelled = output<void>();

    private fb          = inject(FormBuilder);
    private employeeSvc = inject(EmployeeService);
    private branchSvc   = inject(BranchService);
    private userSvc     = inject(UserService);
    private toast       = inject(ToastService);

    saving = signal(false);
    branchOptions = signal<BranchDto[]>([]);
    userOptions   = signal<{ id: number; label: string }[]>([]);

    form = this.fb.group({
        userId:                 [null as number | null, Validators.required],
        joiningDate:            [new Date(), Validators.required],
        designation:            ['', Validators.required],
        basicSalary:            [0, [Validators.required, Validators.min(0)]],
        hourlyRate:             [null as number | null],
        branchId:               [null as number | null, Validators.required],
        emergencyContactName:   [''],
        emergencyContactPhone:  [''],
        isActive:               [true]
    });

    ngOnInit(): void {
        this.loadBranches();

        const e = this.employee();
        if (e) {
            // Editing: user link is fixed, no picker needed.
            this.form.get('userId')?.clearValidators();
            this.form.get('userId')?.updateValueAndValidity();

            this.form.patchValue({
                userId:                e.userId,
                joiningDate:           new Date(e.joiningDate),
                designation:           e.designation,
                basicSalary:           e.basicSalary,
                hourlyRate:            e.hourlyRate,
                branchId:              e.branchId,
                emergencyContactName:  e.emergencyContactName ?? '',
                emergencyContactPhone: e.emergencyContactPhone ?? '',
                isActive:              e.isActive
            });
        } else {
            this.loadAvailableUsers();
        }
    }

    private loadBranches(): void {
        this.branchSvc.getAll().subscribe({ next: res => { if (res.success) this.branchOptions.set(res.data); } });
    }

    /** Users not yet linked to an employee profile — approximated by fetching a large page of users
     * (this feature doesn't need a dedicated "unlinked users" backend endpoint since the create
     * call itself rejects a user who already has a profile). */
    private loadAvailableUsers(): void {
        this.userSvc.getAll(1, 500).subscribe({
            next: res => {
                if (res.success) {
                    this.userOptions.set(res.data.items.map((u: UserDto) => ({
                        id: u.id,
                        label: `${u.firstName} ${u.lastName} (${u.username})`.trim()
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
        const e = this.employee();

        const joiningDateIso = (v.joiningDate as Date).toISOString();

        const req = e
            ? this.employeeSvc.update(e.id, {
                joiningDate:           joiningDateIso,
                designation:           v.designation!,
                basicSalary:           v.basicSalary!,
                hourlyRate:            v.hourlyRate ?? null,
                branchId:              v.branchId!,
                emergencyContactName:  v.emergencyContactName || undefined,
                emergencyContactPhone: v.emergencyContactPhone || undefined,
                isActive:              !!v.isActive
              } as UpdateEmployeeProfileDto)
            : this.employeeSvc.create({
                userId:                v.userId!,
                joiningDate:           joiningDateIso,
                designation:           v.designation!,
                basicSalary:           v.basicSalary!,
                hourlyRate:            v.hourlyRate ?? null,
                branchId:              v.branchId!,
                emergencyContactName:  v.emergencyContactName || undefined,
                emergencyContactPhone: v.emergencyContactPhone || undefined,
                isActive:              !!v.isActive
              } as CreateEmployeeProfileDto);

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
