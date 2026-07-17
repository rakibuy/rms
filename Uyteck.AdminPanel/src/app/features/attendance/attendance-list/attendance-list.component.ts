import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TableLazyLoadEvent } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { SelectModule } from 'primeng/select';
import { DatePickerModule } from 'primeng/datepicker';
import { FormsModule } from '@angular/forms';
import { UyteckTable } from '@/app/shared/components/uyteck-table/uyteck-table';
import { UyteckColumn, UyteckTableConfig } from '@/app/shared/models/table.models';
import { AttendanceService } from '../services/attendance.service';
import { AttendanceDto, AttendanceFilterDto } from '../models/attendance.models';
import { EmployeeService } from '@/app/features/employees/services/employee.service';
import { ToastService } from '@/app/core/services/toast.service';

@Component({
    selector: 'app-attendance-list',
    standalone: true,
    imports: [CommonModule, UyteckTable, ButtonModule, SelectModule, DatePickerModule, FormsModule],
    template: `
        <div class="card p-4">
            <div class="flex flex-col sm:flex-row sm:items-end gap-3 mb-4">
                <div class="flex-1 min-w-[220px]">
                    <label class="block text-sm font-medium mb-1">Employee (for check-in / check-out)</label>
                    <p-select
                        [(ngModel)]="selectedEmployeeId"
                        [options]="employeeOptions()"
                        optionLabel="label"
                        optionValue="id"
                        placeholder="Select employee"
                        [filter]="true"
                        filterBy="label"
                        styleClass="w-full"
                    />
                </div>
                <div class="flex gap-2">
                    <p-button label="Check In" icon="pi pi-sign-in" severity="success"
                              [disabled]="!selectedEmployeeId() || checking()"
                              [loading]="checking() === 'in'"
                              (onClick)="checkIn()" />
                    <p-button label="Check Out" icon="pi pi-sign-out" severity="warn"
                              [disabled]="!selectedEmployeeId() || checking()"
                              [loading]="checking() === 'out'"
                              (onClick)="checkOut()" />
                </div>
            </div>

            <uyteck-table
                [columns]="columns"
                [data]="items()"
                [config]="tableConfig()"
                [loading]="loading()"
                menuUrl="/attendance"
                (onLazyLoad)="onLazyLoad($event)"
            />
        </div>
    `
})
export class AttendanceListComponent implements OnInit {
    private attendanceSvc = inject(AttendanceService);
    private employeeSvc   = inject(EmployeeService);
    private toast         = inject(ToastService);

    items   = signal<AttendanceDto[]>([]);
    loading = signal(true);
    checking = signal<'in' | 'out' | null>(null);
    selectedEmployeeId = signal<number | null>(null);
    employeeOptions = signal<{ id: number; label: string }[]>([]);

    private currentFilter: AttendanceFilterDto = {
        page: 1, pageSize: 10, sortField: 'date', sortOrder: -1
    };

    readonly columns: UyteckColumn[] = [
        { field: 'employeeCode', header: 'Code',   minWidth: '100px' },
        { field: 'employeeName', header: 'Employee', sortable: true, minWidth: '160px' },
        { field: 'date',         header: 'Date',    type: 'date', sortable: true, minWidth: '110px' },
        { field: 'checkInTime',  header: 'Check In',  type: 'date', dateFormat: 'HH:mm', minWidth: '100px' },
        { field: 'checkOutTime', header: 'Check Out', type: 'date', dateFormat: 'HH:mm', minWidth: '100px' },
        { field: 'workedHours',  header: 'Worked Hrs', minWidth: '100px', align: 'right', hideOnMobile: true },
        { field: 'overtimeHours',header: 'OT Hrs',     minWidth: '90px', align: 'right', hideOnMobile: true },
        {
            field: 'status', header: 'Status', type: 'badge', minWidth: '110px', align: 'center',
            badgeSeverity: (val) => {
                switch (val) {
                    case 'PRESENT': return 'success';
                    case 'LATE': return 'warn';
                    case 'HALF_DAY': return 'info';
                    case 'ON_LEAVE': return 'secondary';
                    case 'ABSENT': return 'danger';
                    default: return 'secondary';
                }
            }
        }
    ];

    tableConfig = signal<UyteckTableConfig>({
        title:              'Attendance',
        lazy:               true,
        totalRecords:       0,
        rows:               10,
        rowsPerPageOptions: [10, 25, 50],
        sortField:          'date',
        sortOrder:          -1,
        globalFilter:       false,
        striped:            true
    });

    ngOnInit(): void {
        this.loadEmployees();
        this.loadData();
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

    onLazyLoad(event: TableLazyLoadEvent): void {
        const page     = Math.floor((event.first ?? 0) / (event.rows ?? 10)) + 1;
        const pageSize = event.rows ?? 10;
        this.currentFilter = {
            ...this.currentFilter,
            page,
            pageSize,
            sortField: (event.sortField as string) ?? 'date',
            sortOrder: event.sortOrder ?? -1
        };
        this.loadData();
    }

    private loadData(): void {
        this.loading.set(true);
        this.attendanceSvc.getPaged(this.currentFilter).subscribe({
            next: res => {
                if (res.success) {
                    this.items.set(res.data.items);
                    this.tableConfig.update(c => ({ ...c, totalRecords: res.data.totalCount }));
                }
                this.loading.set(false);
            },
            error: () => this.loading.set(false)
        });
    }

    checkIn(): void {
        const id = this.selectedEmployeeId();
        if (!id) return;
        this.checking.set('in');
        this.attendanceSvc.checkIn(id).subscribe({
            next: res => {
                if (res.success) { this.toast.success('Checked in successfully.'); this.loadData(); }
                else this.toast.error(res.message);
                this.checking.set(null);
            },
            error: () => { this.toast.error('Check-in failed.'); this.checking.set(null); }
        });
    }

    checkOut(): void {
        const id = this.selectedEmployeeId();
        if (!id) return;
        this.checking.set('out');
        this.attendanceSvc.checkOut(id).subscribe({
            next: res => {
                if (res.success) { this.toast.success('Checked out successfully.'); this.loadData(); }
                else this.toast.error(res.message);
                this.checking.set(null);
            },
            error: () => { this.toast.error('Check-out failed.'); this.checking.set(null); }
        });
    }
}
