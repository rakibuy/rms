import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ConfirmationService } from 'primeng/api';
import { DialogModule } from 'primeng/dialog';
import { ButtonModule } from 'primeng/button';
import { UyteckTable } from '@/app/shared/components/uyteck-table/uyteck-table';
import { ConfirmDialogComponent } from '@/app/shared/components/confirm-dialog/confirm-dialog.component';
import { UyteckColumn, UyteckTableConfig } from '@/app/shared/models/table.models';
import { ShiftService } from '../services/shift.service';
import { ShiftDto } from '../models/shift.models';
import { ToastService } from '@/app/core/services/toast.service';
import { ShiftFormComponent } from '../shift-form/shift-form.component';
import { ShiftAssignmentComponent } from '../shift-assignment/shift-assignment.component';

@Component({
    selector: 'app-shift-list',
    standalone: true,
    imports: [CommonModule, UyteckTable, ConfirmDialogComponent, DialogModule, ButtonModule, ShiftFormComponent, ShiftAssignmentComponent],
    providers: [ConfirmationService],
    template: `
        <div class="card p-4">
            <div class="flex justify-end mb-3">
                <p-button label="Assign Employee to Shift" icon="pi pi-calendar-plus"
                          severity="secondary" [outlined]="true" (onClick)="showAssignment = true" />
            </div>

            <uyteck-table
                [columns]="columns"
                [data]="items()"
                [config]="tableConfig()"
                [loading]="loading()"
                menuUrl="/shifts"
                (onAddClick)="openForm(null)"
                (onRowEdit)="openForm($event)"
                (onRowDelete)="confirmDelete($event)"
            />
        </div>

        <p-dialog
            [(visible)]="showForm"
            [header]="editingItem ? 'Edit Shift' : 'Add New Shift'"
            [modal]="true"
            [style]="{width: '500px'}"
            [draggable]="false"
            (onHide)="editingItem = null"
        >
            @if (showForm) {
                <app-shift-form
                    [shift]="editingItem"
                    (saved)="onSaved()"
                    (cancelled)="showForm = false"
                />
            }
        </p-dialog>

        <p-dialog
            [(visible)]="showAssignment"
            header="Shift Assignments"
            [modal]="true"
            [style]="{width: '620px'}"
            [draggable]="false"
        >
            @if (showAssignment) {
                <app-shift-assignment (cancelled)="showAssignment = false" />
            }
        </p-dialog>

        <app-confirm-dialog />
    `
})
export class ShiftListComponent implements OnInit {
    private shiftSvc    = inject(ShiftService);
    private toast       = inject(ToastService);
    private confirmSvc  = inject(ConfirmationService);

    items    = signal<ShiftDto[]>([]);
    loading  = signal(true);
    showForm = false;
    showAssignment = false;
    editingItem: ShiftDto | null = null;

    readonly columns: UyteckColumn[] = [
        { field: 'name',       header: 'Name',       sortable: true, minWidth: '160px' },
        { field: 'startTime',  header: 'Start Time', minWidth: '110px' },
        { field: 'endTime',    header: 'End Time',   minWidth: '110px' },
        { field: 'branchName', header: 'Branch',     minWidth: '140px', hideOnMobile: true, formatter: v => v ?? 'All Branches' },
        {
            field: 'isActive', header: 'Active', type: 'badge', minWidth: '90px', align: 'center',
            formatter:     (val) => val ? 'Active' : 'Inactive',
            badgeSeverity: (val) => val ? 'success' : 'danger'
        }
    ];

    tableConfig = signal<UyteckTableConfig>({
        title:              'Shifts',
        lazy:               false,
        rows:               10,
        rowsPerPageOptions: [10, 25, 50],
        sortField:          'name',
        sortOrder:          1,
        globalFilter:       true,
        globalFilterFields: ['name', 'branchName'],
        addButton:          true,
        addButtonLabel:     'Add Shift',
        showEditAction:     true,
        showDeleteAction:   true,
        striped:            true
    });

    ngOnInit(): void { this.loadData(); }

    private loadData(): void {
        this.loading.set(true);
        this.shiftSvc.getAll().subscribe({
            next: res => {
                if (res.success) this.items.set(res.data);
                this.loading.set(false);
            },
            error: () => this.loading.set(false)
        });
    }

    openForm(item: ShiftDto | null): void {
        this.editingItem = item;
        this.showForm    = true;
    }

    onSaved(): void {
        const wasEditing = !!this.editingItem;
        this.showForm    = false;
        this.editingItem = null;
        this.toast.success(wasEditing ? 'Shift updated successfully.' : 'Shift created successfully.');
        this.loadData();
    }

    confirmDelete(item: ShiftDto): void {
        this.confirmSvc.confirm({
            message:  `Are you sure you want to delete shift <strong>${item.name}</strong>?`,
            header:   'Confirm Delete',
            icon:     'pi pi-exclamation-triangle',
            acceptLabel: 'Delete',
            rejectLabel: 'Cancel',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => this.deleteItem(item.id)
        });
    }

    private deleteItem(id: number): void {
        this.shiftSvc.delete(id).subscribe({
            next: res => {
                if (res.success) { this.toast.success('Shift deleted.'); this.loadData(); }
                else this.toast.error(res.message);
            },
            error: () => this.toast.error('Delete failed.')
        });
    }
}
