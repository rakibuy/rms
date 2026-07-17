import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TableLazyLoadEvent } from 'primeng/table';
import { ConfirmationService } from 'primeng/api';
import { DialogModule } from 'primeng/dialog';
import { ButtonModule } from 'primeng/button';
import { UyteckTable } from '@/app/shared/components/uyteck-table/uyteck-table';
import { ConfirmDialogComponent } from '@/app/shared/components/confirm-dialog/confirm-dialog.component';
import { UyteckColumn, UyteckTableConfig } from '@/app/shared/models/table.models';
import { ExpenseService } from '../services/expense.service';
import { ExpenseDto, ExpenseFilterDto } from '../models/expense.models';
import { ToastService } from '@/app/core/services/toast.service';
import { ExpenseFormComponent } from '../expense-form/expense-form.component';

@Component({
    selector: 'app-expense-list',
    standalone: true,
    imports: [CommonModule, UyteckTable, ConfirmDialogComponent, DialogModule, ButtonModule, ExpenseFormComponent],
    providers: [ConfirmationService],
    template: `
        <div class="card p-4">
            <uyteck-table
                [columns]="columns"
                [data]="items()"
                [config]="tableConfig()"
                [loading]="loading()"
                menuUrl="/expenses"
                (onLazyLoad)="onLazyLoad($event)"
                (onAddClick)="openForm(null)"
                (onRowEdit)="openForm($event)"
                (onRowDelete)="confirmDelete($event)"
                (onRowSelect)="onRowSelect($event)"
                (onRowUnselect)="selected = null"
            />

            @if (selected && selected!.status === 'PENDING') {
                <div class="flex justify-end gap-2 mt-3">
                    <p-button label="Approve" icon="pi pi-check" severity="success"
                              [loading]="acting() === 'approve'" (onClick)="approve()" />
                    <p-button label="Reject" icon="pi pi-times" severity="danger" [outlined]="true"
                              [loading]="acting() === 'reject'" (onClick)="reject()" />
                </div>
            }
        </div>

        <p-dialog
            [(visible)]="showForm"
            [header]="editingItem ? 'Edit Expense' : 'Add New Expense'"
            [modal]="true"
            [style]="{width: '520px'}"
            [draggable]="false"
            (onHide)="editingItem = null"
        >
            @if (showForm) {
                <app-expense-form
                    [expense]="editingItem"
                    (saved)="onSaved()"
                    (cancelled)="showForm = false"
                />
            }
        </p-dialog>

        <app-confirm-dialog />
    `
})
export class ExpenseListComponent implements OnInit {
    private expenseSvc = inject(ExpenseService);
    private toast      = inject(ToastService);
    private confirmSvc = inject(ConfirmationService);

    items    = signal<ExpenseDto[]>([]);
    loading  = signal(true);
    showForm = false;
    editingItem: ExpenseDto | null = null;
    selected: ExpenseDto | null = null;
    acting = signal<'approve' | 'reject' | null>(null);

    private currentFilter: ExpenseFilterDto = {
        page: 1, pageSize: 10, sortField: 'expenseDate', sortOrder: -1
    };

    readonly columns: UyteckColumn[] = [
        { field: 'expenseCategoryName', header: 'Category', sortable: true, minWidth: '160px' },
        { field: 'branchName',          header: 'Branch',   minWidth: '140px', hideOnMobile: true },
        { field: 'amount',              header: 'Amount',   type: 'currency', currencyCode: 'BDT', align: 'right', minWidth: '120px' },
        { field: 'expenseDate',         header: 'Date',     type: 'date', minWidth: '110px' },
        {
            field: 'isRecurring', header: 'Recurring', type: 'badge', minWidth: '110px', align: 'center',
            formatter:     (val, row) => val ? (row.recurrenceFrequency ?? 'Yes') : 'No',
            badgeSeverity: (val) => val ? 'info' : 'secondary'
        },
        {
            field: 'status', header: 'Status', type: 'badge', minWidth: '110px', align: 'center',
            badgeSeverity: (val) => {
                switch (val) {
                    case 'APPROVED': return 'success';
                    case 'REJECTED': return 'danger';
                    case 'PENDING':
                    default: return 'warn';
                }
            }
        }
    ];

    tableConfig = signal<UyteckTableConfig>({
        title:              'Expenses',
        lazy:               true,
        totalRecords:       0,
        rows:               10,
        rowsPerPageOptions: [10, 25, 50],
        sortField:          'expenseDate',
        sortOrder:          -1,
        globalFilter:       false,
        addButton:          true,
        addButtonLabel:     'Add Expense',
        showEditAction:     true,
        showDeleteAction:   true,
        striped:            true,
        selectionMode:      'single'
    });

    ngOnInit(): void { this.loadData(); }

    onLazyLoad(event: TableLazyLoadEvent): void {
        const page     = Math.floor((event.first ?? 0) / (event.rows ?? 10)) + 1;
        const pageSize = event.rows ?? 10;
        this.currentFilter = {
            ...this.currentFilter,
            page,
            pageSize,
            sortField: (event.sortField as string) ?? 'expenseDate',
            sortOrder: event.sortOrder ?? -1
        };
        this.loadData();
    }

    private loadData(): void {
        this.loading.set(true);
        this.expenseSvc.getPaged(this.currentFilter).subscribe({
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

    onRowSelect(row: ExpenseDto): void {
        this.selected = row;
    }

    openForm(item: ExpenseDto | null): void {
        this.editingItem = item;
        this.showForm     = true;
    }

    onSaved(): void {
        const wasEditing = !!this.editingItem;
        this.showForm    = false;
        this.editingItem = null;
        this.toast.success(wasEditing ? 'Expense updated successfully.' : 'Expense created successfully.');
        this.loadData();
    }

    approve(): void {
        if (!this.selected) return;
        this.acting.set('approve');
        this.expenseSvc.approve(this.selected.id).subscribe({
            next: res => {
                if (res.success) { this.toast.success('Expense approved.'); this.selected = null; this.loadData(); }
                else this.toast.error(res.message);
                this.acting.set(null);
            },
            error: () => { this.toast.error('Approve failed.'); this.acting.set(null); }
        });
    }

    reject(): void {
        if (!this.selected) return;
        this.acting.set('reject');
        this.expenseSvc.reject(this.selected.id).subscribe({
            next: res => {
                if (res.success) { this.toast.success('Expense rejected.'); this.selected = null; this.loadData(); }
                else this.toast.error(res.message);
                this.acting.set(null);
            },
            error: () => { this.toast.error('Reject failed.'); this.acting.set(null); }
        });
    }

    confirmDelete(item: ExpenseDto): void {
        this.confirmSvc.confirm({
            message:  `Are you sure you want to delete this expense of <strong>${item.amount}</strong>?`,
            header:   'Confirm Delete',
            icon:     'pi pi-exclamation-triangle',
            acceptLabel: 'Delete',
            rejectLabel: 'Cancel',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => this.deleteItem(item.id)
        });
    }

    private deleteItem(id: number): void {
        this.expenseSvc.delete(id).subscribe({
            next: res => {
                if (res.success) { this.toast.success('Expense deleted.'); this.loadData(); }
                else this.toast.error(res.message);
            },
            error: () => this.toast.error('Delete failed.')
        });
    }
}
