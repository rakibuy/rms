import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TableLazyLoadEvent } from 'primeng/table';
import { ConfirmationService } from 'primeng/api';
import { DialogModule } from 'primeng/dialog';
import { ButtonModule } from 'primeng/button';
import { UyteckTable } from '@/app/shared/components/uyteck-table/uyteck-table';
import { ConfirmDialogComponent } from '@/app/shared/components/confirm-dialog/confirm-dialog.component';
import { UyteckColumn, UyteckTableConfig } from '@/app/shared/models/table.models';
import { CustomerService } from '../services/customer.service';
import { CustomerDto, CustomerFilterDto } from '../models/customer.models';
import { ToastService } from '@/app/core/services/toast.service';
import { CustomerFormComponent } from '../customer-form/customer-form.component';
import { CustomerDetailComponent } from '../customer-detail/customer-detail.component';

@Component({
    selector: 'app-customer-list',
    standalone: true,
    imports: [
        CommonModule, UyteckTable, ConfirmDialogComponent, DialogModule,
        ButtonModule, CustomerFormComponent, CustomerDetailComponent
    ],
    providers: [ConfirmationService],
    template: `
        <div class="card p-4">
            <uyteck-table
                [columns]="columns"
                [data]="customers()"
                [config]="tableConfig()"
                [loading]="loading()"
                menuUrl="/customers"
                (onLazyLoad)="onLazyLoad($event)"
                (onAddClick)="openForm(null)"
                (onRowEdit)="openForm($event)"
                (onRowDelete)="confirmDelete($event)"
                (onRowSelect)="onRowSelect($event)"
                (onRowUnselect)="selectedCustomer = null"
            />

            @if (selectedCustomer) {
                <div class="flex justify-end mt-3">
                    <p-button label="View Order History &amp; Favorites" icon="pi pi-history"
                              severity="secondary" [outlined]="true" (onClick)="showDetail = true" />
                </div>
            }
        </div>

        <p-dialog
            [(visible)]="showForm"
            [header]="editingCustomer ? 'Edit Customer' : 'Add New Customer'"
            [modal]="true"
            [style]="{width: '600px'}"
            [draggable]="false"
            (onHide)="editingCustomer = null"
        >
            @if (showForm) {
                <app-customer-form
                    [customer]="editingCustomer"
                    (saved)="onSaved()"
                    (cancelled)="showForm = false"
                />
            }
        </p-dialog>

        <p-dialog
            [(visible)]="showDetail"
            [header]="selectedCustomer ? ('Customer: ' + selectedCustomer!.name) : 'Customer Details'"
            [modal]="true"
            [style]="{width: '640px'}"
            [draggable]="false"
        >
            @if (showDetail && selectedCustomer) {
                <app-customer-detail [customer]="selectedCustomer!" />
            }
        </p-dialog>

        <app-confirm-dialog />
    `
})
export class CustomerListComponent implements OnInit {
    private customerSvc = inject(CustomerService);
    private toast       = inject(ToastService);
    private confirmSvc  = inject(ConfirmationService);

    customers = signal<CustomerDto[]>([]);
    loading   = signal(true);
    showForm  = false;
    showDetail = false;
    editingCustomer: CustomerDto | null = null;
    selectedCustomer: CustomerDto | null = null;

    private currentFilter: CustomerFilterDto = {
        page: 1, pageSize: 10, sortField: 'name', sortOrder: 1
    };

    readonly columns: UyteckColumn[] = [
        { field: 'name',                header: 'Name',       sortable: true,  minWidth: '150px' },
        { field: 'phone',               header: 'Phone',      sortable: true,  minWidth: '120px' },
        { field: 'email',               header: 'Email',      minWidth: '160px', hideOnMobile: true },
        { field: 'membershipLevelName', header: 'Tier',       minWidth: '100px' },
        { field: 'loyaltyPoints',       header: 'Points',     type: 'number', align: 'right', width: '100px' },
        { field: 'walletBalance',       header: 'Wallet',     type: 'currency', currencyCode: 'BDT', align: 'right', width: '120px' },
        {
            field: 'isActive', header: 'Status', type: 'badge', minWidth: '100px', align: 'center',
            formatter:     (val) => val ? 'Active' : 'Inactive',
            badgeSeverity: (val) => val ? 'success' : 'danger'
        }
    ];

    tableConfig = signal<UyteckTableConfig>({
        title:              'Customers',
        lazy:               true,
        totalRecords:       0,
        rows:               10,
        rowsPerPageOptions: [10, 25, 50],
        sortField:          'name',
        sortOrder:          1,
        globalFilter:       false,
        addButton:          true,
        addButtonLabel:     'Add Customer',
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
        this.customerSvc.getPaged(this.currentFilter).subscribe({
            next: res => {
                if (res.success) {
                    this.customers.set(res.data.items);
                    this.tableConfig.update(c => ({ ...c, totalRecords: res.data.totalCount }));
                }
                this.loading.set(false);
            },
            error: () => this.loading.set(false)
        });
    }

    onRowSelect(row: CustomerDto): void {
        this.selectedCustomer = row;
    }

    openForm(customer: CustomerDto | null): void {
        this.editingCustomer = customer;
        this.showForm        = true;
    }

    onSaved(): void {
        const wasEditing = !!this.editingCustomer;
        this.showForm        = false;
        this.editingCustomer = null;
        this.toast.success(wasEditing ? 'Customer updated successfully.' : 'Customer created successfully.');
        this.loadData();
    }

    confirmDelete(customer: CustomerDto): void {
        this.confirmSvc.confirm({
            message:  `Are you sure you want to delete customer <strong>${customer.name}</strong>?`,
            header:   'Confirm Delete',
            icon:     'pi pi-exclamation-triangle',
            acceptLabel: 'Delete',
            rejectLabel: 'Cancel',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => this.deleteCustomer(customer.id)
        });
    }

    private deleteCustomer(id: number): void {
        this.customerSvc.delete(id).subscribe({
            next: res => {
                if (res.success) { this.toast.success('Customer deleted.'); this.loadData(); }
                else this.toast.error(res.message);
            },
            error: () => this.toast.error('Delete failed.')
        });
    }
}
