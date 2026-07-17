import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { TableLazyLoadEvent } from 'primeng/table';
import { ConfirmationService } from 'primeng/api';
import { DialogModule } from 'primeng/dialog';
import { UyteckTable } from '@/app/shared/components/uyteck-table/uyteck-table';
import { ConfirmDialogComponent } from '@/app/shared/components/confirm-dialog/confirm-dialog.component';
import { UyteckColumn, UyteckTableConfig } from '@/app/shared/models/table.models';
import { MenuCategoryService } from '../services/menu-category.service';
import { MenuCategoryDto, MenuCategoryFilterDto } from '../models/menu-category.models';
import { ToastService } from '@/app/core/services/toast.service';
import { MenuCategoryFormComponent } from '../menu-category-form/menu-category-form.component';

@Component({
    selector: 'app-menu-category-list',
    standalone: true,
    imports: [
        CommonModule, RouterModule, UyteckTable,
        ConfirmDialogComponent, DialogModule, MenuCategoryFormComponent
    ],
    providers: [ConfirmationService],
    template: `
        <div class="card p-4">
            <uyteck-table
                [columns]="columns"
                [data]="categories()"
                [config]="tableConfig()"
                [loading]="loading()"
                menuUrl="/menu-categories"
                (onLazyLoad)="onLazyLoad($event)"
                (onAddClick)="openForm(null)"
                (onRowEdit)="openForm($event)"
                (onRowDelete)="confirmDelete($event)"
            />
        </div>

        <p-dialog
            [(visible)]="showForm"
            [header]="editingCategory ? 'Edit Category' : 'Add New Category'"
            [modal]="true"
            [style]="{width: '560px'}"
            [draggable]="false"
            (onHide)="editingCategory = null"
        >
            @if (showForm) {
                <app-menu-category-form
                    [category]="editingCategory"
                    (saved)="onSaved()"
                    (cancelled)="showForm = false"
                />
            }
        </p-dialog>

        <app-confirm-dialog />
    `
})
export class MenuCategoryListComponent implements OnInit {
    private categorySvc = inject(MenuCategoryService);
    private toast       = inject(ToastService);
    private confirmSvc  = inject(ConfirmationService);

    categories = signal<MenuCategoryDto[]>([]);
    loading    = signal(true);
    showForm   = false;
    editingCategory: MenuCategoryDto | null = null;

    private currentFilter: MenuCategoryFilterDto = {
        page: 1, pageSize: 10, sortField: 'displayOrder', sortOrder: 1
    };

    readonly columns: UyteckColumn[] = [
        { field: 'name',         header: 'Name',        sortable: true,  minWidth: '160px' },
        { field: 'description',  header: 'Description', minWidth: '200px', hideOnMobile: true },
        { field: 'displayOrder', header: 'Order',       sortable: true, type: 'number', minWidth: '90px', align: 'center' },
        { field: 'branchName',   header: 'Branch',      minWidth: '140px', formatter: (val) => val ?? 'All Branches' },
        {
            field: 'isActive', header: 'Status', type: 'badge', minWidth: '100px', align: 'center',
            formatter:    (val) => val ? 'Active' : 'Inactive',
            badgeSeverity: (val) => val ? 'success' : 'danger'
        }
    ];

    tableConfig = signal<UyteckTableConfig>({
        title:              'Menu Categories',
        lazy:               true,
        totalRecords:       0,
        rows:               10,
        rowsPerPageOptions: [10, 25, 50],
        sortField:          'displayOrder',
        sortOrder:          1,
        globalFilter:       false,
        addButton:          true,
        addButtonLabel:     'Add Category',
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
            sortField: (event.sortField as string) ?? 'displayOrder',
            sortOrder: event.sortOrder ?? 1
        };
        this.loadData();
    }

    private loadData(): void {
        this.loading.set(true);
        this.categorySvc.getPaged(this.currentFilter).subscribe({
            next: res => {
                if (res.success) {
                    this.categories.set(res.data.items);
                    this.tableConfig.update(c => ({ ...c, totalRecords: res.data.totalCount }));
                }
                this.loading.set(false);
            },
            error: () => this.loading.set(false)
        });
    }

    openForm(category: MenuCategoryDto | null): void {
        this.editingCategory = category;
        this.showForm        = true;
    }

    onSaved(): void {
        const wasEditing = !!this.editingCategory;
        this.showForm        = false;
        this.editingCategory = null;
        this.toast.success(wasEditing ? 'Category updated successfully.' : 'Category created successfully.');
        this.loadData();
    }

    confirmDelete(category: MenuCategoryDto): void {
        this.confirmSvc.confirm({
            message:  `Are you sure you want to delete category <strong>${category.name}</strong>?`,
            header:   'Confirm Delete',
            icon:     'pi pi-exclamation-triangle',
            acceptLabel: 'Delete',
            rejectLabel: 'Cancel',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => this.deleteCategory(category.id)
        });
    }

    private deleteCategory(id: number): void {
        this.categorySvc.delete(id).subscribe({
            next: res => {
                if (res.success) { this.toast.success('Category deleted.'); this.loadData(); }
                else this.toast.error(res.message);
            },
            error: () => this.toast.error('Delete failed.')
        });
    }
}
