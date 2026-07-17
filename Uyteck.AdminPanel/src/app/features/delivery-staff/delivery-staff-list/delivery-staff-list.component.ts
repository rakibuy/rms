import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TableLazyLoadEvent } from 'primeng/table';
import { ConfirmationService } from 'primeng/api';
import { DialogModule } from 'primeng/dialog';
import { UyteckTable } from '@/app/shared/components/uyteck-table/uyteck-table';
import { ConfirmDialogComponent } from '@/app/shared/components/confirm-dialog/confirm-dialog.component';
import { UyteckColumn, UyteckTableConfig } from '@/app/shared/models/table.models';
import { DeliveryStaffService } from '../services/delivery-staff.service';
import { DeliveryPersonDto, DeliveryPersonFilterDto } from '../models/delivery-staff.models';
import { ToastService } from '@/app/core/services/toast.service';
import { DeliveryStaffFormComponent } from '../delivery-staff-form/delivery-staff-form.component';

@Component({
    selector: 'app-delivery-staff-list',
    standalone: true,
    imports: [CommonModule, UyteckTable, ConfirmDialogComponent, DialogModule, DeliveryStaffFormComponent],
    providers: [ConfirmationService],
    template: `
        <div class="card p-4">
            <uyteck-table
                [columns]="columns"
                [data]="items()"
                [config]="tableConfig()"
                [loading]="loading()"
                menuUrl="/delivery-staff"
                (onLazyLoad)="onLazyLoad($event)"
                (onAddClick)="openForm(null)"
                (onRowEdit)="openForm($event)"
                (onRowDelete)="confirmDelete($event)"
            />
        </div>

        <p-dialog
            [(visible)]="showForm"
            [header]="editingItem ? 'Edit Delivery Person' : 'Add New Delivery Person'"
            [modal]="true"
            [style]="{width: '520px'}"
            [draggable]="false"
            (onHide)="editingItem = null"
        >
            @if (showForm) {
                <app-delivery-staff-form
                    [deliveryPerson]="editingItem"
                    (saved)="onSaved()"
                    (cancelled)="showForm = false"
                />
            }
        </p-dialog>

        <app-confirm-dialog />
    `
})
export class DeliveryStaffListComponent implements OnInit {
    private deliveryStaffSvc = inject(DeliveryStaffService);
    private toast            = inject(ToastService);
    private confirmSvc       = inject(ConfirmationService);

    items    = signal<DeliveryPersonDto[]>([]);
    loading  = signal(true);
    showForm = false;
    editingItem: DeliveryPersonDto | null = null;

    private currentFilter: DeliveryPersonFilterDto = {
        page: 1, pageSize: 10, sortField: 'name', sortOrder: 1
    };

    private static readonly STATUS_SEVERITY: Record<string, 'success' | 'info' | 'secondary'> = {
        AVAILABLE:   'success',
        ON_DELIVERY: 'info',
        OFF_DUTY:    'secondary'
    };

    readonly columns: UyteckColumn[] = [
        { field: 'name',        header: 'Name',        sortable: true, minWidth: '160px' },
        { field: 'phone',       header: 'Phone',       minWidth: '120px' },
        { field: 'vehicleInfo', header: 'Vehicle',     minWidth: '160px', hideOnMobile: true },
        { field: 'branchName',  header: 'Branch',      minWidth: '140px', hideOnMobile: true },
        {
            field: 'currentStatus', header: 'Status', type: 'badge', minWidth: '120px', align: 'center',
            formatter:     (val) => (val as string).replace('_', ' '),
            badgeSeverity: (val) => DeliveryStaffListComponent.STATUS_SEVERITY[val as string] ?? 'secondary'
        },
        {
            field: 'isActive', header: 'Active', type: 'badge', minWidth: '90px', align: 'center',
            formatter:     (val) => val ? 'Active' : 'Inactive',
            badgeSeverity: (val) => val ? 'success' : 'danger'
        }
    ];

    tableConfig = signal<UyteckTableConfig>({
        title:              'Delivery Staff',
        lazy:               true,
        totalRecords:       0,
        rows:               10,
        rowsPerPageOptions: [10, 25, 50],
        sortField:          'name',
        sortOrder:          1,
        globalFilter:       false,
        addButton:          true,
        addButtonLabel:     'Add Delivery Person',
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
            sortField: (event.sortField as string) ?? 'name',
            sortOrder: event.sortOrder ?? 1
        };
        this.loadData();
    }

    private loadData(): void {
        this.loading.set(true);
        this.deliveryStaffSvc.getPaged(this.currentFilter).subscribe({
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

    openForm(item: DeliveryPersonDto | null): void {
        this.editingItem = item;
        this.showForm     = true;
    }

    onSaved(): void {
        const wasEditing = !!this.editingItem;
        this.showForm    = false;
        this.editingItem = null;
        this.toast.success(wasEditing ? 'Delivery person updated successfully.' : 'Delivery person created successfully.');
        this.loadData();
    }

    confirmDelete(item: DeliveryPersonDto): void {
        this.confirmSvc.confirm({
            message:  `Are you sure you want to delete delivery person <strong>${item.name}</strong>?`,
            header:   'Confirm Delete',
            icon:     'pi pi-exclamation-triangle',
            acceptLabel: 'Delete',
            rejectLabel: 'Cancel',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => this.deleteItem(item.id)
        });
    }

    private deleteItem(id: number): void {
        this.deliveryStaffSvc.delete(id).subscribe({
            next: res => {
                if (res.success) { this.toast.success('Delivery person deleted.'); this.loadData(); }
                else this.toast.error(res.message);
            },
            error: () => this.toast.error('Delete failed.')
        });
    }
}
