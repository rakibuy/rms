import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TableLazyLoadEvent } from 'primeng/table';
import { ConfirmationService } from 'primeng/api';
import { DialogModule } from 'primeng/dialog';
import { ButtonModule } from 'primeng/button';
import { UyteckTable } from '@/app/shared/components/uyteck-table/uyteck-table';
import { ConfirmDialogComponent } from '@/app/shared/components/confirm-dialog/confirm-dialog.component';
import { UyteckColumn, UyteckTableConfig } from '@/app/shared/models/table.models';
import { PurchaseOrderService } from '../services/purchase-order.service';
import { PurchaseOrderDto, PurchaseOrderFilterDto } from '../models/purchase-order.models';
import { ToastService } from '@/app/core/services/toast.service';
import { PurchaseOrderFormComponent } from '../purchase-order-form/purchase-order-form.component';
import { ReceiveGoodsComponent } from '../receive-goods/receive-goods.component';
import { RecordPaymentComponent } from '../receive-goods/record-payment.component';

@Component({
    selector: 'app-purchase-order-list',
    standalone: true,
    imports: [
        CommonModule, UyteckTable, ConfirmDialogComponent, DialogModule, ButtonModule,
        PurchaseOrderFormComponent, ReceiveGoodsComponent, RecordPaymentComponent
    ],
    providers: [ConfirmationService],
    template: `
        <div class="card p-4">
            <uyteck-table
                [columns]="columns"
                [data]="orders()"
                [config]="tableConfig()"
                [loading]="loading()"
                menuUrl="/purchase-orders"
                (onLazyLoad)="onLazyLoad($event)"
                (onAddClick)="showForm = true"
                (onRowDelete)="confirmCancel($event)"
                (onRowSelect)="onRowSelect($event)"
                (onRowUnselect)="selected = null"
            />

            @if (selected) {
                <div class="flex justify-end gap-2 mt-3">
                    @if (selected!.status === 'DRAFT') {
                        <p-button label="Submit" icon="pi pi-send" severity="info" [outlined]="true" (onClick)="submit()" />
                    }
                    @if (selected!.status === 'ORDERED' || selected!.status === 'PARTIALLY_RECEIVED') {
                        <p-button label="Receive Goods" icon="pi pi-inbox" severity="success" [outlined]="true" (onClick)="showReceive = true" />
                    }
                    @if (selected!.dueAmount > 0 && selected!.status !== 'CANCELLED') {
                        <p-button label="Record Payment" icon="pi pi-wallet" severity="secondary" [outlined]="true" (onClick)="showPayment = true" />
                    }
                </div>
            }
        </div>

        <p-dialog
            [(visible)]="showForm"
            header="Add New Purchase Order"
            [modal]="true"
            [style]="{width: '760px'}"
            [draggable]="false"
        >
            @if (showForm) {
                <app-purchase-order-form
                    (saved)="onSaved()"
                    (cancelled)="showForm = false"
                />
            }
        </p-dialog>

        <p-dialog
            [(visible)]="showReceive"
            [header]="selected ? ('Receive Goods: ' + selected!.purchaseOrderNumber) : 'Receive Goods'"
            [modal]="true"
            [style]="{width: '640px'}"
            [draggable]="false"
        >
            @if (showReceive && selected) {
                <app-receive-goods
                    [order]="selected!"
                    (saved)="onReceived()"
                    (cancelled)="showReceive = false"
                />
            }
        </p-dialog>

        <p-dialog
            [(visible)]="showPayment"
            [header]="selected ? ('Record Payment: ' + selected!.purchaseOrderNumber) : 'Record Payment'"
            [modal]="true"
            [style]="{width: '420px'}"
            [draggable]="false"
        >
            @if (showPayment && selected) {
                <app-record-payment
                    [order]="selected!"
                    (saved)="onPaymentRecorded()"
                    (cancelled)="showPayment = false"
                />
            }
        </p-dialog>

        <app-confirm-dialog />
    `
})
export class PurchaseOrderListComponent implements OnInit {
    private purchaseOrderSvc = inject(PurchaseOrderService);
    private toast            = inject(ToastService);
    private confirmSvc       = inject(ConfirmationService);

    orders  = signal<PurchaseOrderDto[]>([]);
    loading = signal(true);
    showForm    = false;
    showReceive = false;
    showPayment = false;
    selected: PurchaseOrderDto | null = null;

    private currentFilter: PurchaseOrderFilterDto = {
        page: 1, pageSize: 10, sortField: 'createdAt', sortOrder: -1
    };

    readonly columns: UyteckColumn[] = [
        { field: 'purchaseOrderNumber', header: 'PO Number',  sortable: true, minWidth: '130px' },
        { field: 'supplierName',        header: 'Supplier',   minWidth: '160px' },
        { field: 'branchName',          header: 'Branch',     minWidth: '140px', hideOnMobile: true },
        {
            field: 'status', header: 'Status', type: 'badge', minWidth: '140px', align: 'center',
            formatter:     (val) => this.statusLabel(val),
            badgeSeverity: (val) => this.statusSeverity(val)
        },
        { field: 'totalAmount', header: 'Total',   type: 'currency', currencyCode: 'BDT', align: 'right', minWidth: '110px' },
        { field: 'dueAmount',   header: 'Due',     type: 'currency', currencyCode: 'BDT', align: 'right', minWidth: '110px' },
        {
            field: 'paymentStatus', header: 'Payment', type: 'badge', minWidth: '120px', align: 'center',
            formatter:     (val) => val,
            badgeSeverity: (val) => val === 'PAID' ? 'success' : val === 'PARTIALLY_PAID' ? 'warn' : 'danger'
        },
        { field: 'orderDate', header: 'Order Date', type: 'date', minWidth: '120px', hideOnMobile: true }
    ];

    tableConfig = signal<UyteckTableConfig>({
        title:              'Purchase Orders',
        lazy:               true,
        totalRecords:       0,
        rows:               10,
        rowsPerPageOptions: [10, 25, 50],
        sortField:          'createdAt',
        sortOrder:          -1,
        globalFilter:       false,
        addButton:          true,
        addButtonLabel:     'Add Purchase Order',
        showEditAction:     false,
        showDeleteAction:   true,
        striped:            true,
        selectionMode:      'single'
    });

    ngOnInit(): void { this.loadData(); }

    private statusLabel(status: string): string {
        return status.replace('_', ' ');
    }

    private statusSeverity(status: string): 'success' | 'info' | 'warn' | 'danger' | 'secondary' {
        switch (status) {
            case 'RECEIVED': return 'success';
            case 'PARTIALLY_RECEIVED': return 'info';
            case 'ORDERED': return 'warn';
            case 'CANCELLED': return 'danger';
            default: return 'secondary';
        }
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
        this.purchaseOrderSvc.getPaged(this.currentFilter).subscribe({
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

    onRowSelect(row: PurchaseOrderDto): void {
        this.selected = row;
    }

    onSaved(): void {
        this.showForm = false;
        this.toast.success('Purchase order created successfully.');
        this.loadData();
    }

    onReceived(): void {
        this.showReceive = false;
        this.selected = null;
        this.toast.success('Goods received successfully.');
        this.loadData();
    }

    onPaymentRecorded(): void {
        this.showPayment = false;
        this.selected = null;
        this.toast.success('Payment recorded successfully.');
        this.loadData();
    }

    submit(): void {
        if (!this.selected) return;
        this.purchaseOrderSvc.submit(this.selected.id).subscribe({
            next: res => {
                if (res.success) { this.toast.success('Purchase order submitted.'); this.selected = null; this.loadData(); }
                else this.toast.error(res.message);
            },
            error: () => this.toast.error('Submit failed.')
        });
    }

    confirmCancel(order: PurchaseOrderDto): void {
        this.confirmSvc.confirm({
            message:  `Are you sure you want to cancel purchase order <strong>${order.purchaseOrderNumber}</strong>?`,
            header:   'Confirm Cancel',
            icon:     'pi pi-exclamation-triangle',
            acceptLabel: 'Cancel PO',
            rejectLabel: 'Back',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => this.cancelOrder(order.id)
        });
    }

    private cancelOrder(id: number): void {
        this.purchaseOrderSvc.cancel(id).subscribe({
            next: res => {
                if (res.success) { this.toast.success('Purchase order cancelled.'); this.selected = null; this.loadData(); }
                else this.toast.error(res.message);
            },
            error: () => this.toast.error('Cancel failed.')
        });
    }
}
