import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TableLazyLoadEvent } from 'primeng/table';
import { ConfirmationService } from 'primeng/api';
import { DialogModule } from 'primeng/dialog';
import { ButtonModule } from 'primeng/button';
import { UyteckTable } from '@/app/shared/components/uyteck-table/uyteck-table';
import { ConfirmDialogComponent } from '@/app/shared/components/confirm-dialog/confirm-dialog.component';
import { UyteckColumn, UyteckTableConfig } from '@/app/shared/models/table.models';
import { PrinterService } from '../services/printer.service';
import { PrinterDto, PrinterFilterDto } from '../models/printer.models';
import { ToastService } from '@/app/core/services/toast.service';
import { PrinterFormComponent } from '../printer-form/printer-form.component';

@Component({
    selector: 'app-printer-list',
    standalone: true,
    imports: [CommonModule, UyteckTable, ConfirmDialogComponent, DialogModule, ButtonModule, PrinterFormComponent],
    providers: [ConfirmationService],
    template: `
        <div class="card p-4">
            <uyteck-table
                [columns]="columns"
                [data]="items()"
                [config]="tableConfig()"
                [loading]="loading()"
                menuUrl="/printers"
                (onLazyLoad)="onLazyLoad($event)"
                (onAddClick)="openForm(null)"
                (onRowEdit)="openForm($event)"
                (onRowDelete)="confirmDelete($event)"
                (onRowSelect)="onRowSelect($event)"
                (onRowUnselect)="selected = null"
            />

            @if (selected && !selected!.isDefault) {
                <div class="flex justify-end mt-3">
                    <p-button label="Set as Default" icon="pi pi-star"
                              severity="secondary" [outlined]="true" (onClick)="setDefault()" />
                </div>
            }
        </div>

        <p-dialog
            [(visible)]="showForm"
            [header]="editingItem ? 'Edit Printer' : 'Add New Printer'"
            [modal]="true"
            [style]="{width: '520px'}"
            [draggable]="false"
            (onHide)="editingItem = null"
        >
            @if (showForm) {
                <app-printer-form
                    [printer]="editingItem"
                    (saved)="onSaved()"
                    (cancelled)="showForm = false"
                />
            }
        </p-dialog>

        <app-confirm-dialog />
    `
})
export class PrinterListComponent implements OnInit {
    private printerSvc  = inject(PrinterService);
    private toast       = inject(ToastService);
    private confirmSvc  = inject(ConfirmationService);

    items      = signal<PrinterDto[]>([]);
    loading    = signal(true);
    showForm   = false;
    editingItem: PrinterDto | null = null;
    selected: PrinterDto | null = null;

    private currentFilter: PrinterFilterDto = {
        page: 1, pageSize: 10, sortField: 'name', sortOrder: 1
    };

    readonly columns: UyteckColumn[] = [
        { field: 'name',        header: 'Name',       sortable: true, minWidth: '160px' },
        {
            field: 'printerType', header: 'Type', type: 'badge', minWidth: '110px', align: 'center',
            formatter: (val) => val
        },
        { field: 'branchName',      header: 'Branch',     minWidth: '140px' },
        { field: 'connectionInfo',  header: 'Connection', minWidth: '160px', hideOnMobile: true },
        {
            field: 'isDefault', header: 'Default', type: 'badge', minWidth: '100px', align: 'center',
            formatter:     (val) => val ? 'Default' : '-',
            badgeSeverity: (val) => val ? 'info' : 'secondary'
        },
        {
            field: 'isActive', header: 'Status', type: 'badge', minWidth: '100px', align: 'center',
            formatter:     (val) => val ? 'Active' : 'Inactive',
            badgeSeverity: (val) => val ? 'success' : 'secondary'
        }
    ];

    tableConfig = signal<UyteckTableConfig>({
        title:              'Printers',
        lazy:               true,
        totalRecords:       0,
        rows:               10,
        rowsPerPageOptions: [10, 25, 50],
        sortField:          'name',
        sortOrder:          1,
        globalFilter:       false,
        addButton:          true,
        addButtonLabel:     'Add Printer',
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
        this.printerSvc.getPaged(this.currentFilter).subscribe({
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

    onRowSelect(row: PrinterDto): void {
        this.selected = row;
    }

    openForm(item: PrinterDto | null): void {
        this.editingItem = item;
        this.showForm     = true;
    }

    onSaved(): void {
        const wasEditing = !!this.editingItem;
        this.showForm    = false;
        this.editingItem = null;
        this.toast.success(wasEditing ? 'Printer updated successfully.' : 'Printer created successfully.');
        this.loadData();
    }

    setDefault(): void {
        if (!this.selected) return;
        this.printerSvc.setDefault(this.selected.id).subscribe({
            next: res => {
                if (res.success) { this.toast.success('Default printer updated.'); this.selected = null; this.loadData(); }
                else this.toast.error(res.message);
            },
            error: () => this.toast.error('Set default failed.')
        });
    }

    confirmDelete(item: PrinterDto): void {
        this.confirmSvc.confirm({
            message:  `Are you sure you want to delete printer <strong>${item.name}</strong>?`,
            header:   'Confirm Delete',
            icon:     'pi pi-exclamation-triangle',
            acceptLabel: 'Delete',
            rejectLabel: 'Cancel',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => this.deleteItem(item.id)
        });
    }

    private deleteItem(id: number): void {
        this.printerSvc.delete(id).subscribe({
            next: res => {
                if (res.success) { this.toast.success('Printer deleted.'); this.loadData(); }
                else this.toast.error(res.message);
            },
            error: () => this.toast.error('Delete failed.')
        });
    }
}
