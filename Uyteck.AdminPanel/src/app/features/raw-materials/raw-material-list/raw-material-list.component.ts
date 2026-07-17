import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TableLazyLoadEvent } from 'primeng/table';
import { ConfirmationService } from 'primeng/api';
import { DialogModule } from 'primeng/dialog';
import { ButtonModule } from 'primeng/button';
import { UyteckTable } from '@/app/shared/components/uyteck-table/uyteck-table';
import { ConfirmDialogComponent } from '@/app/shared/components/confirm-dialog/confirm-dialog.component';
import { UyteckColumn, UyteckTableConfig } from '@/app/shared/models/table.models';
import { RawMaterialService } from '../services/raw-material.service';
import { RawMaterialDto, RawMaterialFilterDto } from '../models/raw-material.models';
import { ToastService } from '@/app/core/services/toast.service';
import { RawMaterialFormComponent } from '../raw-material-form/raw-material-form.component';
import { StockAdjustmentFormComponent } from '../raw-material-form/stock-adjustment-form.component';

@Component({
    selector: 'app-raw-material-list',
    standalone: true,
    imports: [
        CommonModule, UyteckTable, ConfirmDialogComponent, DialogModule,
        ButtonModule, RawMaterialFormComponent, StockAdjustmentFormComponent
    ],
    providers: [ConfirmationService],
    template: `
        <div class="card p-4">
            <uyteck-table
                [columns]="columns"
                [data]="items()"
                [config]="tableConfig()"
                [loading]="loading()"
                menuUrl="/raw-materials"
                (onLazyLoad)="onLazyLoad($event)"
                (onAddClick)="openForm(null)"
                (onRowEdit)="openForm($event)"
                (onRowDelete)="confirmDelete($event)"
                (onRowSelect)="onRowSelect($event)"
                (onRowUnselect)="selected = null"
            />

            @if (selected) {
                <div class="flex justify-end mt-3">
                    <p-button label="Adjust Stock" icon="pi pi-sliders-h"
                              severity="secondary" [outlined]="true" (onClick)="showAdjust = true" />
                </div>
            }
        </div>

        <p-dialog
            [(visible)]="showForm"
            [header]="editingItem ? 'Edit Raw Material' : 'Add New Raw Material'"
            [modal]="true"
            [style]="{width: '520px'}"
            [draggable]="false"
            (onHide)="editingItem = null"
        >
            @if (showForm) {
                <app-raw-material-form
                    [material]="editingItem"
                    (saved)="onSaved()"
                    (cancelled)="showForm = false"
                />
            }
        </p-dialog>

        <p-dialog
            [(visible)]="showAdjust"
            [header]="selected ? ('Adjust Stock: ' + selected!.name) : 'Adjust Stock'"
            [modal]="true"
            [style]="{width: '440px'}"
            [draggable]="false"
        >
            @if (showAdjust && selected) {
                <app-stock-adjustment-form
                    [material]="selected!"
                    (saved)="onAdjusted()"
                    (cancelled)="showAdjust = false"
                />
            }
        </p-dialog>

        <app-confirm-dialog />
    `
})
export class RawMaterialListComponent implements OnInit {
    private rawMaterialSvc = inject(RawMaterialService);
    private toast          = inject(ToastService);
    private confirmSvc     = inject(ConfirmationService);

    items      = signal<RawMaterialDto[]>([]);
    loading    = signal(true);
    showForm   = false;
    showAdjust = false;
    editingItem: RawMaterialDto | null = null;
    selected: RawMaterialDto | null = null;

    private currentFilter: RawMaterialFilterDto = {
        page: 1, pageSize: 10, sortField: 'name', sortOrder: 1
    };

    readonly columns: UyteckColumn[] = [
        { field: 'name',         header: 'Name',         sortable: true,  minWidth: '160px' },
        { field: 'unit',         header: 'Unit',         minWidth: '80px' },
        { field: 'currentStock', header: 'Current Stock', type: 'number', align: 'right', minWidth: '120px' },
        { field: 'reorderLevel', header: 'Reorder Level', type: 'number', align: 'right', minWidth: '120px', hideOnMobile: true },
        { field: 'costPerUnit',  header: 'Cost/Unit',    type: 'currency', currencyCode: 'BDT', align: 'right', minWidth: '110px' },
        { field: 'branchName',   header: 'Branch',       minWidth: '140px', hideOnMobile: true },
        {
            field: 'isLowStock', header: 'Stock Status', type: 'badge', minWidth: '110px', align: 'center',
            formatter:     (val) => val ? 'Low Stock' : 'OK',
            badgeSeverity: (val) => val ? 'danger' : 'success'
        },
        {
            field: 'isActive', header: 'Status', type: 'badge', minWidth: '100px', align: 'center',
            formatter:     (val) => val ? 'Active' : 'Inactive',
            badgeSeverity: (val) => val ? 'success' : 'secondary'
        }
    ];

    tableConfig = signal<UyteckTableConfig>({
        title:              'Raw Materials',
        lazy:               true,
        totalRecords:       0,
        rows:               10,
        rowsPerPageOptions: [10, 25, 50],
        sortField:          'name',
        sortOrder:          1,
        globalFilter:       false,
        addButton:          true,
        addButtonLabel:     'Add Raw Material',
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
            sortField: (event.sortField as string) ?? 'name',
            sortOrder: event.sortOrder ?? 1
        };
        this.loadData();
    }

    private loadData(): void {
        this.loading.set(true);
        this.rawMaterialSvc.getPaged(this.currentFilter).subscribe({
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

    onRowSelect(row: RawMaterialDto): void {
        this.selected = row;
    }

    openForm(item: RawMaterialDto | null): void {
        this.editingItem = item;
        this.showForm     = true;
    }

    onSaved(): void {
        const wasEditing = !!this.editingItem;
        this.showForm    = false;
        this.editingItem = null;
        this.toast.success(wasEditing ? 'Raw material updated successfully.' : 'Raw material created successfully.');
        this.loadData();
    }

    onAdjusted(): void {
        this.showAdjust = false;
        this.toast.success('Stock adjustment recorded.');
        this.loadData();
    }

    confirmDelete(item: RawMaterialDto): void {
        this.confirmSvc.confirm({
            message:  `Are you sure you want to delete raw material <strong>${item.name}</strong>?`,
            header:   'Confirm Delete',
            icon:     'pi pi-exclamation-triangle',
            acceptLabel: 'Delete',
            rejectLabel: 'Cancel',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => this.deleteItem(item.id)
        });
    }

    private deleteItem(id: number): void {
        this.rawMaterialSvc.delete(id).subscribe({
            next: res => {
                if (res.success) { this.toast.success('Raw material deleted.'); this.loadData(); }
                else this.toast.error(res.message);
            },
            error: () => this.toast.error('Delete failed.')
        });
    }
}
