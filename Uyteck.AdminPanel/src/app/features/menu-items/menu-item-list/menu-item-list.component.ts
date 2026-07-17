import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { TableLazyLoadEvent } from 'primeng/table';
import { ConfirmationService } from 'primeng/api';
import { DialogModule } from 'primeng/dialog';
import { SelectModule } from 'primeng/select';
import { UyteckTable } from '@/app/shared/components/uyteck-table/uyteck-table';
import { ConfirmDialogComponent } from '@/app/shared/components/confirm-dialog/confirm-dialog.component';
import { UyteckColumn, UyteckTableConfig } from '@/app/shared/models/table.models';
import { MenuItemService } from '../services/menu-item.service';
import { MenuItemDto, MenuItemFilterDto } from '../models/menu-item.models';
import { MenuCategoryService } from '@/app/features/menu-categories/services/menu-category.service';
import { MenuCategoryDto } from '@/app/features/menu-categories/models/menu-category.models';
import { ToastService } from '@/app/core/services/toast.service';
import { MenuItemFormComponent } from '../menu-item-form/menu-item-form.component';

@Component({
    selector: 'app-menu-item-list',
    standalone: true,
    imports: [
        CommonModule, RouterModule, FormsModule, UyteckTable,
        ConfirmDialogComponent, DialogModule, SelectModule, MenuItemFormComponent
    ],
    providers: [ConfirmationService],
    template: `
        <div class="card p-4">
            <div class="flex items-center justify-end gap-2 mb-3">
                <label class="text-sm text-muted-color">Category:</label>
                <p-select
                    [options]="categoryOptions()"
                    [(ngModel)]="categoryFilter"
                    optionLabel="name"
                    optionValue="id"
                    placeholder="All Categories"
                    [showClear]="true"
                    (onChange)="onCategoryFilterChange()"
                    styleClass="w-56"
                />
            </div>

            <uyteck-table
                [columns]="columns"
                [data]="items()"
                [config]="tableConfig()"
                [loading]="loading()"
                menuUrl="/menu-items"
                (onLazyLoad)="onLazyLoad($event)"
                (onAddClick)="openForm(null)"
                (onRowEdit)="openForm($event)"
                (onRowDelete)="confirmDelete($event)"
            />
        </div>

        <p-dialog
            [(visible)]="showForm"
            [header]="editingItem ? 'Edit Menu Item' : 'Add New Menu Item'"
            [modal]="true"
            [style]="{width: '720px'}"
            [draggable]="false"
            (onHide)="editingItem = null"
        >
            @if (showForm) {
                <app-menu-item-form
                    [item]="editingItem"
                    (saved)="onSaved()"
                    (cancelled)="showForm = false"
                />
            }
        </p-dialog>

        <app-confirm-dialog />
    `
})
export class MenuItemListComponent implements OnInit {
    private itemSvc     = inject(MenuItemService);
    private categorySvc = inject(MenuCategoryService);
    private toast       = inject(ToastService);
    private confirmSvc  = inject(ConfirmationService);

    items    = signal<MenuItemDto[]>([]);
    loading  = signal(true);
    showForm = false;
    editingItem: MenuItemDto | null = null;
    categoryOptions = signal<MenuCategoryDto[]>([]);
    categoryFilter: number | null = null;

    private currentFilter: MenuItemFilterDto = {
        page: 1, pageSize: 10, sortField: 'name', sortOrder: 1
    };

    readonly columns: UyteckColumn[] = [
        { field: 'name',         header: 'Name',       sortable: true, minWidth: '160px' },
        { field: 'categoryName', header: 'Category',   minWidth: '140px' },
        { field: 'price',        header: 'Price',      sortable: true, type: 'currency', currencyCode: 'BDT', align: 'right' },
        {
            field: 'availability', header: 'Availability', type: 'badge', minWidth: '120px', align: 'center',
            formatter:     (val) => this.availabilityLabel(val),
            badgeSeverity: (val) => this.availabilitySeverity(val)
        },
        {
            field: 'isActive', header: 'Status', type: 'badge', minWidth: '100px', align: 'center',
            formatter:    (val) => val ? 'Active' : 'Inactive',
            badgeSeverity: (val) => val ? 'success' : 'danger'
        }
    ];

    tableConfig = signal<UyteckTableConfig>({
        title:              'Menu Items',
        lazy:               true,
        totalRecords:       0,
        rows:               10,
        rowsPerPageOptions: [10, 25, 50],
        sortField:          'name',
        sortOrder:          1,
        globalFilter:       false,
        addButton:          true,
        addButtonLabel:     'Add Menu Item',
        showEditAction:     true,
        showDeleteAction:   true,
        striped:            true
    });

    ngOnInit(): void {
        this.loadCategories();
        this.loadData();
    }

    private loadCategories(): void {
        this.categorySvc.getAll().subscribe({
            next: res => { if (res.success) this.categoryOptions.set(res.data); }
        });
    }

    onCategoryFilterChange(): void {
        this.currentFilter = { ...this.currentFilter, categoryId: this.categoryFilter, page: 1 };
        this.loadData();
    }

    onLazyLoad(event: TableLazyLoadEvent): void {
        const page     = Math.floor((event.first ?? 0) / (event.rows ?? 10)) + 1;
        const pageSize = event.rows ?? 10;
        this.currentFilter = {
            ...this.currentFilter,
            page,
            pageSize,
            sortField: (event.sortField as string) ?? 'name',
            sortOrder: event.sortOrder ?? 1
        };
        this.loadData();
    }

    private loadData(): void {
        this.loading.set(true);
        this.itemSvc.getPaged(this.currentFilter).subscribe({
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

    openForm(item: MenuItemDto | null): void {
        this.editingItem = item;
        this.showForm    = true;
    }

    onSaved(): void {
        const wasEditing = !!this.editingItem;
        this.showForm    = false;
        this.editingItem = null;
        this.toast.success(wasEditing ? 'Menu item updated successfully.' : 'Menu item created successfully.');
        this.loadData();
    }

    confirmDelete(item: MenuItemDto): void {
        this.confirmSvc.confirm({
            message:  `Are you sure you want to delete menu item <strong>${item.name}</strong>?`,
            header:   'Confirm Delete',
            icon:     'pi pi-exclamation-triangle',
            acceptLabel: 'Delete',
            rejectLabel: 'Cancel',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => this.deleteItem(item.id)
        });
    }

    private deleteItem(id: number): void {
        this.itemSvc.delete(id).subscribe({
            next: res => {
                if (res.success) { this.toast.success('Menu item deleted.'); this.loadData(); }
                else this.toast.error(res.message);
            },
            error: () => this.toast.error('Delete failed.')
        });
    }

    availabilityLabel(val: string): string {
        switch (val) {
            case 'AVAILABLE':    return 'Available';
            case 'OUT_OF_STOCK': return 'Out of Stock';
            case 'HIDDEN':       return 'Hidden';
            default:             return val;
        }
    }

    availabilitySeverity(val: string): 'success' | 'warn' | 'danger' | 'secondary' {
        switch (val) {
            case 'AVAILABLE':    return 'success';
            case 'OUT_OF_STOCK': return 'warn';
            case 'HIDDEN':       return 'secondary';
            default:             return 'secondary';
        }
    }
}
