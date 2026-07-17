// ============================================================
// stock-transfer-list.component.ts – list + request/approve/ship/receive/cancel workflow
// ============================================================
import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TableLazyLoadEvent } from 'primeng/table';
import { ConfirmationService } from 'primeng/api';
import { DialogModule } from 'primeng/dialog';
import { ButtonModule } from 'primeng/button';
import { UyteckTable } from '@/app/shared/components/uyteck-table/uyteck-table';
import { ConfirmDialogComponent } from '@/app/shared/components/confirm-dialog/confirm-dialog.component';
import { UyteckColumn, UyteckTableConfig } from '@/app/shared/models/table.models';
import { StockTransferService } from '../services/stock-transfer.service';
import { StockTransferDto, StockTransferFilterDto } from '../models/stock-transfer.models';
import { ToastService } from '@/app/core/services/toast.service';
import { StockTransferFormComponent } from '../stock-transfer-form/stock-transfer-form.component';

@Component({
    selector: 'app-stock-transfer-list',
    standalone: true,
    imports: [CommonModule, UyteckTable, ConfirmDialogComponent, DialogModule, ButtonModule, StockTransferFormComponent],
    providers: [ConfirmationService],
    template: `
        <div class="card p-4">
            <uyteck-table
                [columns]="columns"
                [data]="transfers()"
                [config]="tableConfig()"
                [loading]="loading()"
                menuUrl="/stock-transfers"
                (onLazyLoad)="onLazyLoad($event)"
                (onAddClick)="showForm = true"
                (onRowSelect)="onRowSelect($event)"
                (onRowUnselect)="selected = null"
            />

            @if (selected) {
                <div class="flex justify-end gap-2 mt-3">
                    @if (selected!.status === 'PENDING') {
                        <p-button label="Approve" icon="pi pi-check" severity="info" [outlined]="true" (onClick)="approve()" />
                    }
                    @if (selected!.status === 'APPROVED') {
                        <p-button label="Ship" icon="pi pi-send" severity="warn" [outlined]="true" (onClick)="ship()" />
                    }
                    @if (selected!.status === 'IN_TRANSIT') {
                        <p-button label="Receive" icon="pi pi-inbox" severity="success" [outlined]="true" (onClick)="receive()" />
                    }
                    @if (selected!.status === 'PENDING' || selected!.status === 'APPROVED') {
                        <p-button label="Cancel Transfer" icon="pi pi-times" severity="danger" [outlined]="true" (onClick)="confirmCancel()" />
                    }
                </div>
            }
        </div>

        <p-dialog
            [(visible)]="showForm"
            header="Request Stock Transfer"
            [modal]="true"
            [style]="{width: '560px'}"
            [draggable]="false"
        >
            @if (showForm) {
                <app-stock-transfer-form
                    (saved)="onSaved()"
                    (cancelled)="showForm = false"
                />
            }
        </p-dialog>

        <app-confirm-dialog />
    `
})
export class StockTransferListComponent implements OnInit {
    private stockTransferSvc = inject(StockTransferService);
    private toast            = inject(ToastService);
    private confirmSvc       = inject(ConfirmationService);

    transfers = signal<StockTransferDto[]>([]);
    loading   = signal(true);
    showForm  = false;
    selected: StockTransferDto | null = null;

    private currentFilter: StockTransferFilterDto = {
        page: 1, pageSize: 10, sortField: 'createdAt', sortOrder: -1
    };

    readonly columns: UyteckColumn[] = [
        { field: 'fromBranchName',  header: 'From Branch', minWidth: '140px' },
        { field: 'toBranchName',    header: 'To Branch',   minWidth: '140px' },
        { field: 'rawMaterialName', header: 'Raw Material', minWidth: '150px' },
        { field: 'quantity', header: 'Quantity', type: 'number', align: 'right', minWidth: '100px',
            formatter: (val, row) => `${val} ${row.unit ?? ''}` },
        {
            field: 'status', header: 'Status', type: 'badge', minWidth: '130px', align: 'center',
            formatter:     (val) => val.replace('_', ' '),
            badgeSeverity: (val) => this.statusSeverity(val)
        },
        { field: 'requestedByUserName', header: 'Requested By', minWidth: '130px', hideOnMobile: true },
        { field: 'transferDate', header: 'Transfer Date', type: 'date', minWidth: '120px', hideOnMobile: true }
    ];

    tableConfig = signal<UyteckTableConfig>({
        title:              'Stock Transfers',
        lazy:               true,
        totalRecords:       0,
        rows:               10,
        rowsPerPageOptions: [10, 25, 50],
        sortField:          'createdAt',
        sortOrder:          -1,
        globalFilter:       false,
        addButton:          true,
        addButtonLabel:     'Request Transfer',
        showEditAction:     false,
        showDeleteAction:   false,
        striped:            true,
        selectionMode:      'single'
    });

    ngOnInit(): void { this.loadData(); }

    private statusSeverity(status: string): 'success' | 'info' | 'warn' | 'danger' | 'secondary' {
        switch (status) {
            case 'RECEIVED': return 'success';
            case 'IN_TRANSIT': return 'info';
            case 'APPROVED': return 'warn';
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
        this.stockTransferSvc.getPaged(this.currentFilter).subscribe({
            next: res => {
                if (res.success) {
                    this.transfers.set(res.data.items);
                    this.tableConfig.update(c => ({ ...c, totalRecords: res.data.totalCount }));
                }
                this.loading.set(false);
            },
            error: () => this.loading.set(false)
        });
    }

    onRowSelect(row: StockTransferDto): void {
        this.selected = row;
    }

    onSaved(): void {
        this.showForm = false;
        this.toast.success('Stock transfer requested successfully.');
        this.loadData();
    }

    approve(): void {
        if (!this.selected) return;
        this.stockTransferSvc.approve(this.selected.id).subscribe({
            next: res => {
                if (res.success) { this.toast.success('Stock transfer approved.'); this.selected = null; this.loadData(); }
                else this.toast.error(res.message);
            },
            error: () => this.toast.error('Approve failed.')
        });
    }

    ship(): void {
        if (!this.selected) return;
        this.stockTransferSvc.ship(this.selected.id).subscribe({
            next: res => {
                if (res.success) { this.toast.success('Stock transfer shipped — stock deducted at source.'); this.selected = null; this.loadData(); }
                else this.toast.error(res.message);
            },
            error: () => this.toast.error('Ship failed.')
        });
    }

    receive(): void {
        if (!this.selected) return;
        this.stockTransferSvc.receive(this.selected.id).subscribe({
            next: res => {
                if (res.success) { this.toast.success('Stock transfer received — stock added at destination.'); this.selected = null; this.loadData(); }
                else this.toast.error(res.message);
            },
            error: () => this.toast.error('Receive failed.')
        });
    }

    confirmCancel(): void {
        if (!this.selected) return;
        this.confirmSvc.confirm({
            message:  `Are you sure you want to cancel this stock transfer?`,
            header:   'Confirm Cancel',
            icon:     'pi pi-exclamation-triangle',
            acceptLabel: 'Cancel Transfer',
            rejectLabel: 'Back',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => this.cancelTransfer()
        });
    }

    private cancelTransfer(): void {
        if (!this.selected) return;
        this.stockTransferSvc.cancel(this.selected.id).subscribe({
            next: res => {
                if (res.success) { this.toast.success('Stock transfer cancelled.'); this.selected = null; this.loadData(); }
                else this.toast.error(res.message);
            },
            error: () => this.toast.error('Cancel failed.')
        });
    }
}
