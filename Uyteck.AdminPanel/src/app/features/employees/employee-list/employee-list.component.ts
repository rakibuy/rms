import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TableLazyLoadEvent } from 'primeng/table';
import { ConfirmationService } from 'primeng/api';
import { DialogModule } from 'primeng/dialog';
import { UyteckTable } from '@/app/shared/components/uyteck-table/uyteck-table';
import { ConfirmDialogComponent } from '@/app/shared/components/confirm-dialog/confirm-dialog.component';
import { UyteckColumn, UyteckTableConfig } from '@/app/shared/models/table.models';
import { EmployeeService } from '../services/employee.service';
import { EmployeeProfileDto, EmployeeProfileFilterDto } from '../models/employee.models';
import { ToastService } from '@/app/core/services/toast.service';
import { EmployeeFormComponent } from '../employee-form/employee-form.component';

@Component({
    selector: 'app-employee-list',
    standalone: true,
    imports: [CommonModule, UyteckTable, ConfirmDialogComponent, DialogModule, EmployeeFormComponent],
    providers: [ConfirmationService],
    template: `
        <div class="card p-4">
            <uyteck-table
                [columns]="columns"
                [data]="items()"
                [config]="tableConfig()"
                [loading]="loading()"
                menuUrl="/employees"
                (onLazyLoad)="onLazyLoad($event)"
                (onAddClick)="openForm(null)"
                (onRowEdit)="openForm($event)"
                (onRowDelete)="confirmDelete($event)"
            />
        </div>

        <p-dialog
            [(visible)]="showForm"
            [header]="editingItem ? 'Edit Employee' : 'Add New Employee'"
            [modal]="true"
            [style]="{width: '560px'}"
            [draggable]="false"
            (onHide)="editingItem = null"
        >
            @if (showForm) {
                <app-employee-form
                    [employee]="editingItem"
                    (saved)="onSaved()"
                    (cancelled)="showForm = false"
                />
            }
        </p-dialog>

        <app-confirm-dialog />
    `
})
export class EmployeeListComponent implements OnInit {
    private employeeSvc = inject(EmployeeService);
    private toast       = inject(ToastService);
    private confirmSvc  = inject(ConfirmationService);

    items    = signal<EmployeeProfileDto[]>([]);
    loading  = signal(true);
    showForm = false;
    editingItem: EmployeeProfileDto | null = null;

    private currentFilter: EmployeeProfileFilterDto = {
        page: 1, pageSize: 10, sortField: 'employeeCode', sortOrder: 1
    };

    readonly columns: UyteckColumn[] = [
        { field: 'employeeCode',   header: 'Code',        sortable: true, minWidth: '110px' },
        { field: 'userFullName',   header: 'Name',         sortable: true, minWidth: '160px' },
        { field: 'designation',    header: 'Designation',  minWidth: '140px' },
        { field: 'branchName',     header: 'Branch',       minWidth: '140px', hideOnMobile: true },
        { field: 'basicSalary',    header: 'Basic Salary', type: 'currency', currencyCode: 'BDT', align: 'right', minWidth: '130px' },
        {
            field: 'isActive', header: 'Active', type: 'badge', minWidth: '90px', align: 'center',
            formatter:     (val) => val ? 'Active' : 'Inactive',
            badgeSeverity: (val) => val ? 'success' : 'danger'
        }
    ];

    tableConfig = signal<UyteckTableConfig>({
        title:              'Employees',
        lazy:               true,
        totalRecords:       0,
        rows:               10,
        rowsPerPageOptions: [10, 25, 50],
        sortField:          'employeeCode',
        sortOrder:          1,
        globalFilter:       true,
        globalFilterFields: ['employeeCode', 'userFullName', 'designation'],
        addButton:          true,
        addButtonLabel:     'Add Employee',
        showEditAction:     true,
        showDeleteAction:   true,
        striped:            true
    });

    ngOnInit(): void { this.loadData(); }

    onLazyLoad(event: TableLazyLoadEvent): void {
        const page     = Math.floor((event.first ?? 0) / (event.rows ?? 10)) + 1;
        const pageSize = event.rows ?? 10;
        this.currentFilter = {
            ...this.currentFilter,
            page,
            pageSize,
            search:    event.globalFilter as string ?? undefined,
            sortField: (event.sortField as string) ?? 'employeeCode',
            sortOrder: event.sortOrder ?? 1
        };
        this.loadData();
    }

    private loadData(): void {
        this.loading.set(true);
        this.employeeSvc.getPaged(this.currentFilter).subscribe({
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

    openForm(item: EmployeeProfileDto | null): void {
        this.editingItem = item;
        this.showForm     = true;
    }

    onSaved(): void {
        const wasEditing = !!this.editingItem;
        this.showForm    = false;
        this.editingItem = null;
        this.toast.success(wasEditing ? 'Employee updated successfully.' : 'Employee created successfully.');
        this.loadData();
    }

    confirmDelete(item: EmployeeProfileDto): void {
        this.confirmSvc.confirm({
            message:  `Are you sure you want to delete employee <strong>${item.employeeCode}</strong>?`,
            header:   'Confirm Delete',
            icon:     'pi pi-exclamation-triangle',
            acceptLabel: 'Delete',
            rejectLabel: 'Cancel',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => this.deleteItem(item.id)
        });
    }

    private deleteItem(id: number): void {
        this.employeeSvc.delete(id).subscribe({
            next: res => {
                if (res.success) { this.toast.success('Employee deleted.'); this.loadData(); }
                else this.toast.error(res.message);
            },
            error: () => this.toast.error('Delete failed.')
        });
    }
}
