import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TableLazyLoadEvent } from 'primeng/table';
import { ConfirmationService } from 'primeng/api';
import { DialogModule } from 'primeng/dialog';
import { ButtonModule } from 'primeng/button';
import { UyteckTable } from '@/app/shared/components/uyteck-table/uyteck-table';
import { ConfirmDialogComponent } from '@/app/shared/components/confirm-dialog/confirm-dialog.component';
import { UyteckColumn, UyteckTableConfig } from '@/app/shared/models/table.models';
import { SupplierService } from '../services/supplier.service';
import { SupplierDto, SupplierFilterDto } from '../models/supplier.models';
import { ToastService } from '@/app/core/services/toast.service';
import { SupplierFormComponent } from '../supplier-form/supplier-form.component';
import { SupplierDetailComponent } from './supplier-detail.component';

@Component({
    selector: 'app-supplier-list',
    standalone: true,
    imports: [
        CommonModule, UyteckTable, ConfirmDialogComponent, DialogModule,
        ButtonModule, SupplierFormComponent, SupplierDetailComponent
    ],
    providers: [ConfirmationService],
    template: `
        <div class="card p-4">
            <uyteck-table
                [columns]="columns"
                [data]="suppliers()"
                [config]="tableConfig()"
                [loading]="loading()"
                menuUrl="/suppliers"
                (onLazyLoad)="onLazyLoad($event)"
                (onAddClick)="openForm(null)"
                (onRowEdit)="openForm($event)"
                (onRowDelete)="confirmDelete($event)"
                (onRowSelect)="onRowSelect($event)"
                (onRowUnselect)="selected = null"
            />

            @if (selected) {
                <div class="flex justify-end mt-3">
                    <p-button label="View Due &amp; Purchase History" icon="pi pi-wallet"
                              severity="secondary" [outlined]="true" (onClick)="showDetail = true" />
                </div>
            }
        </div>

        <p-dialog
            [(visible)]="showForm"
            [header]="editingSupplier ? 'Edit Supplier' : 'Add New Supplier'"
            [modal]="true"
            [style]="{width: '560px'}"
            [draggable]="false"
            (onHide)="editingSupplier = null"
        >
            @if (showForm) {
                <app-supplier-form
                    [supplier]="editingSupplier"
                    (saved)="onSaved()"
                    (cancelled)="showForm = false"
                />
            }
        </p-dialog>

        <p-dialog
            [(visible)]="showDetail"
            [header]="selected ? ('Supplier: ' + selected!.companyName) : 'Supplier Details'"
            [modal]="true"
            [style]="{width: '600px'}"
            [draggable]="false"
        >
            @if (showDetail && selected) {
                <app-supplier-detail [supplier]="selected!" />
            }
        </p-dialog>

        <app-confirm-dialog />
    `
})
export class SupplierListComponent implements OnInit {
    private supplierSvc = inject(SupplierService);
    private toast       = inject(ToastService);
    private confirmSvc  = inject(ConfirmationService);

    suppliers = signal<SupplierDto[]>([]);
    loading   = signal(true);
    showForm  = false;
    showDetail = false;
    editingSupplier: SupplierDto | null = null;
    selected: SupplierDto | null = null;

    private currentFilter: SupplierFilterDto = {
        page: 1, pageSize: 10, sortField: 'companyName', sortOrder: 1
    };

    readonly columns: UyteckColumn[] = [
        { field: 'companyName',   header: 'Company Name', sortable: true,  minWidth: '180px' },
        { field: 'contactPerson', header: 'Contact',      minWidth: '140px', hideOnMobile: true },
        { field: 'phone',         header: 'Phone',        minWidth: '120px' },
        { field: 'email',         header: 'Email',        minWidth: '160px', hideOnMobile: true },
        {
            field: 'isActive', header: 'Status', type: 'badge', minWidth: '100px', align: 'center',
            formatter:     (val) => val ? 'Active' : 'Inactive',
            badgeSeverity: (val) => val ? 'success' : 'danger'
        }
    ];

    tableConfig = signal<UyteckTableConfig>({
        title:              'Suppliers',
        lazy:               true,
        totalRecords:       0,
        rows:               10,
        rowsPerPageOptions: [10, 25, 50],
        sortField:          'companyName',
        sortOrder:          1,
        globalFilter:       false,
        addButton:          true,
        addButtonLabel:     'Add Supplier',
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
            sortField: (event.sortField as string) ?? 'companyName',
            sortOrder: event.sortOrder ?? 1
        };
        this.loadData();
    }

    private loadData(): void {
        this.loading.set(true);
        this.supplierSvc.getPaged(this.currentFilter).subscribe({
            next: res => {
                if (res.success) {
                    this.suppliers.set(res.data.items);
                    this.tableConfig.update(c => ({ ...c, totalRecords: res.data.totalCount }));
                }
                this.loading.set(false);
            },
            error: () => this.loading.set(false)
        });
    }

    onRowSelect(row: SupplierDto): void {
        this.selected = row;
    }

    openForm(supplier: SupplierDto | null): void {
        this.editingSupplier = supplier;
        this.showForm        = true;
    }

    onSaved(): void {
        const wasEditing = !!this.editingSupplier;
        this.showForm        = false;
        this.editingSupplier = null;
        this.toast.success(wasEditing ? 'Supplier updated successfully.' : 'Supplier created successfully.');
        this.loadData();
    }

    confirmDelete(supplier: SupplierDto): void {
        this.confirmSvc.confirm({
            message:  `Are you sure you want to delete supplier <strong>${supplier.companyName}</strong>?`,
            header:   'Confirm Delete',
            icon:     'pi pi-exclamation-triangle',
            acceptLabel: 'Delete',
            rejectLabel: 'Cancel',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => this.deleteSupplier(supplier.id)
        });
    }

    private deleteSupplier(id: number): void {
        this.supplierSvc.delete(id).subscribe({
            next: res => {
                if (res.success) { this.toast.success('Supplier deleted.'); this.loadData(); }
                else this.toast.error(res.message);
            },
            error: () => this.toast.error('Delete failed.')
        });
    }
}
