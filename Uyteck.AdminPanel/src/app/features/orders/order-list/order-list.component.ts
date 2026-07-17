// ============================================================
// order-list.component.ts – admin order list (read-only + cancel)
// ============================================================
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
import { OrderService } from '../services/order.service';
import { OrderDto, OrderFilterDto, OrderStatus, PaymentStatus } from '../models/order.models';
import { BranchService } from '@/app/features/branches/services/branch.service';
import { BranchDto } from '@/app/features/branches/models/branch.models';
import { ToastService } from '@/app/core/services/toast.service';
import { OrderDetailComponent } from '../order-detail/order-detail.component';

@Component({
    selector: 'app-order-list',
    standalone: true,
    imports: [
        CommonModule, RouterModule, FormsModule, UyteckTable,
        ConfirmDialogComponent, DialogModule, SelectModule, OrderDetailComponent
    ],
    providers: [ConfirmationService],
    template: `
        <div class="card p-4">
            <div class="flex items-center justify-end gap-2 mb-3">
                <label class="text-sm text-muted-color">Branch:</label>
                <p-select
                    [options]="branchOptions()"
                    [(ngModel)]="branchFilter"
                    optionLabel="name"
                    optionValue="id"
                    placeholder="All Branches"
                    [showClear]="true"
                    (onChange)="onBranchFilterChange()"
                    styleClass="w-56"
                />
            </div>

            <uyteck-table
                [columns]="columns"
                [data]="orders()"
                [config]="tableConfig()"
                [loading]="loading()"
                menuUrl="/orders"
                (onLazyLoad)="onLazyLoad($event)"
                (onRowEdit)="viewOrder($event)"
                (onRowDelete)="confirmCancel($event)"
            />
        </div>

        <p-dialog
            [(visible)]="showDetail"
            header="Order Detail"
            [modal]="true"
            [style]="{width: '640px'}"
            [draggable]="false"
        >
            @if (showDetail) {
                <app-order-detail [order]="selectedOrder" (closed)="showDetail = false" />
            }
        </p-dialog>

        <app-confirm-dialog />
    `
})
export class OrderListComponent implements OnInit {
    private orderSvc  = inject(OrderService);
    private branchSvc = inject(BranchService);
    private toast     = inject(ToastService);
    private confirmSvc = inject(ConfirmationService);

    orders  = signal<OrderDto[]>([]);
    loading = signal(true);
    branchOptions = signal<BranchDto[]>([]);
    branchFilter: number | null = null;

    showDetail = false;
    selectedOrder: OrderDto | null = null;

    private currentFilter: OrderFilterDto = {
        page: 1, pageSize: 10, sortField: 'createdAt', sortOrder: -1
    };

    readonly columns: UyteckColumn[] = [
        { field: 'orderNumber',    header: 'Order #',  sortable: true, minWidth: '130px' },
        { field: 'orderType',      header: 'Type',      minWidth: '100px' },
        {
            field: 'status', header: 'Status', type: 'badge', minWidth: '110px', align: 'center',
            badgeSeverity: (val) => this.statusSeverity(val)
        },
        { field: 'tableNumber',    header: 'Table',     minWidth: '90px', hideOnMobile: true },
        { field: 'totalAmount',    header: 'Total',      type: 'currency', currencyCode: 'BDT', align: 'right', sortable: true },
        {
            field: 'paymentStatus', header: 'Payment', type: 'badge', minWidth: '110px', align: 'center',
            badgeSeverity: (val) => this.paymentSeverity(val)
        },
        { field: 'createdAt', header: 'Created', type: 'date', dateFormat: 'dd MMM yyyy, hh:mm a', sortable: true, hideOnMobile: true }
    ];

    tableConfig = signal<UyteckTableConfig>({
        title:              'Orders',
        lazy:               true,
        totalRecords:       0,
        rows:               10,
        rowsPerPageOptions: [10, 25, 50],
        sortField:          'createdAt',
        sortOrder:          -1,
        globalFilter:       false,
        addButton:          false,
        showEditAction:     true,
        showDeleteAction:   true,
        striped:            true
    });

    ngOnInit(): void {
        this.loadBranches();
        this.loadData();
    }

    private loadBranches(): void {
        this.branchSvc.getAll().subscribe({
            next: res => { if (res.success) this.branchOptions.set(res.data); }
        });
    }

    onBranchFilterChange(): void {
        this.currentFilter = { ...this.currentFilter, branchId: this.branchFilter, page: 1 };
        this.loadData();
    }

    onLazyLoad(event: TableLazyLoadEvent): void {
        const page     = Math.floor((event.first ?? 0) / (event.rows ?? 10)) + 1;
        const pageSize = event.rows ?? 10;
        this.currentFilter = {
            ...this.currentFilter,
            page,
            pageSize,
            sortField: (event.sortField as string) ?? 'createdAt',
            sortOrder: event.sortOrder ?? -1
        };
        this.loadData();
    }

    private loadData(): void {
        this.loading.set(true);
        this.orderSvc.getPaged(this.currentFilter).subscribe({
            next: res => {
                if (res.success) {
                    this.orders.set(res.data.items);
                    this.tableConfig.update(c => ({ ...c, totalRecords: res.data.totalCount }));
                }
                this.loading.set(false);
            },
            error: () => this.loading.set(false)
        });
    }

    viewOrder(order: OrderDto): void {
        this.orderSvc.getById(order.id).subscribe({
            next: res => {
                if (res.success) {
                    this.selectedOrder = res.data;
                    this.showDetail = true;
                }
            }
        });
    }

    confirmCancel(order: OrderDto): void {
        this.confirmSvc.confirm({
            message:  `Are you sure you want to cancel order <strong>${order.orderNumber}</strong>?`,
            header:   'Confirm Cancel',
            icon:     'pi pi-exclamation-triangle',
            acceptLabel: 'Cancel Order',
            rejectLabel: 'Keep Order',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => this.cancelOrder(order.id)
        });
    }

    private cancelOrder(id: number): void {
        this.orderSvc.delete(id).subscribe({
            next: res => {
                if (res.success) {
                    this.toast.success('Order cancelled.');
                    this.loadData();
                } else this.toast.error(res.message);
            },
            error: () => this.toast.error('Cancel failed.')
        });
    }

    statusSeverity(val: OrderStatus): 'success' | 'warn' | 'danger' | 'info' | 'secondary' {
        switch (val) {
            case 'DRAFT':     return 'secondary';
            case 'PENDING':   return 'warn';
            case 'ACCEPTED':  return 'info';
            case 'COOKING':   return 'info';
            case 'READY':     return 'success';
            case 'DELIVERED': return 'success';
            case 'CANCELLED': return 'danger';
            default:          return 'secondary';
        }
    }

    paymentSeverity(val: PaymentStatus): 'success' | 'warn' | 'danger' | 'info' | 'secondary' {
        switch (val) {
            case 'UNPAID':         return 'danger';
            case 'PARTIALLY_PAID': return 'warn';
            case 'PAID':           return 'success';
            case 'REFUNDED':       return 'secondary';
            default:                return 'secondary';
        }
    }
}
