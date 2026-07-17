// ============================================================
// expense-category-list.component.ts – List/CRUD for expense categories
// ============================================================
import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ConfirmationService } from 'primeng/api';
import { DialogModule } from 'primeng/dialog';
import { UyteckTable } from '@/app/shared/components/uyteck-table/uyteck-table';
import { ConfirmDialogComponent } from '@/app/shared/components/confirm-dialog/confirm-dialog.component';
import { UyteckColumn, UyteckTableConfig } from '@/app/shared/models/table.models';
import { ExpenseCategoryService } from '../services/expense-category.service';
import { ExpenseCategoryDto } from '../models/expense-category.models';
import { ToastService } from '@/app/core/services/toast.service';
import { ExpenseCategoryFormComponent } from '../expense-category-form/expense-category-form.component';

@Component({
    selector: 'app-expense-category-list',
    standalone: true,
    imports: [CommonModule, UyteckTable, ConfirmDialogComponent, DialogModule, ExpenseCategoryFormComponent],
    providers: [ConfirmationService],
    template: `
        <div class="card p-4">
            <uyteck-table
                [columns]="columns"
                [data]="items()"
                [config]="tableConfig"
                [loading]="loading()"
                menuUrl="/expense-categories"
                (onAddClick)="openForm(null)"
                (onRowEdit)="openForm($event)"
                (onRowDelete)="confirmDelete($event)"
            />
        </div>

        <p-dialog
            [(visible)]="showForm"
            [header]="editingItem ? 'Edit Expense Category' : 'Add New Expense Category'"
            [modal]="true"
            [style]="{width: '480px'}"
            [draggable]="false"
            (onHide)="editingItem = null"
        >
            @if (showForm) {
                <app-expense-category-form
                    [category]="editingItem"
                    (saved)="onSaved()"
                    (cancelled)="showForm = false"
                />
            }
        </p-dialog>

        <app-confirm-dialog />
    `
})
export class ExpenseCategoryListComponent implements OnInit {
    private categorySvc = inject(ExpenseCategoryService);
    private toast       = inject(ToastService);
    private confirmSvc  = inject(ConfirmationService);

    items    = signal<ExpenseCategoryDto[]>([]);
    loading  = signal(true);
    showForm = false;
    editingItem: ExpenseCategoryDto | null = null;

    readonly columns: UyteckColumn[] = [
        { field: 'name',        header: 'Name',        sortable: true, minWidth: '180px' },
        { field: 'description', header: 'Description', minWidth: '220px', hideOnMobile: true },
        {
            field: 'isActive', header: 'Status', type: 'badge', minWidth: '100px', align: 'center',
            formatter:     (val) => val ? 'Active' : 'Inactive',
            badgeSeverity: (val) => val ? 'success' : 'secondary'
        }
    ];

    tableConfig: UyteckTableConfig = {
        title:              'Expense Categories',
        lazy:               false,
        rows:               10,
        rowsPerPageOptions: [10, 25, 50],
        globalFilter:       true,
        globalFilterFields: ['name', 'description'],
        addButton:          true,
        addButtonLabel:     'Add Expense Category',
        showEditAction:     true,
        showDeleteAction:   true,
        striped:            true
    };

    ngOnInit(): void { this.loadData(); }

    private loadData(): void {
        this.loading.set(true);
        this.categorySvc.getAll().subscribe({
            next: res => {
                if (res.success) this.items.set(res.data);
                this.loading.set(false);
            },
            error: () => this.loading.set(false)
        });
    }

    openForm(item: ExpenseCategoryDto | null): void {
        this.editingItem = item;
        this.showForm     = true;
    }

    onSaved(): void {
        const wasEditing = !!this.editingItem;
        this.showForm    = false;
        this.editingItem = null;
        this.toast.success(wasEditing ? 'Expense category updated successfully.' : 'Expense category created successfully.');
        this.loadData();
    }

    confirmDelete(item: ExpenseCategoryDto): void {
        this.confirmSvc.confirm({
            message:  `Are you sure you want to delete expense category <strong>${item.name}</strong>?`,
            header:   'Confirm Delete',
            icon:     'pi pi-exclamation-triangle',
            acceptLabel: 'Delete',
            rejectLabel: 'Cancel',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => this.deleteItem(item.id)
        });
    }

    private deleteItem(id: number): void {
        this.categorySvc.delete(id).subscribe({
            next: res => {
                if (res.success) { this.toast.success('Expense category deleted.'); this.loadData(); }
                else this.toast.error(res.message);
            },
            error: () => this.toast.error('Delete failed.')
        });
    }
}
