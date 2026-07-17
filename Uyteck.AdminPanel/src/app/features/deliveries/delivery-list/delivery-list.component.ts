// ============================================================
// delivery-list.component.ts – admin deliveries list (auto-created, view + workflow actions only)
// ============================================================
import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TableLazyLoadEvent } from 'primeng/table';
import { DialogModule } from 'primeng/dialog';
import { ButtonModule } from 'primeng/button';
import { UyteckTable } from '@/app/shared/components/uyteck-table/uyteck-table';
import { UyteckColumn, UyteckTableConfig } from '@/app/shared/models/table.models';
import { DeliveryService } from '../services/delivery.service';
import { DeliveryDto, DeliveryFilterDto, DeliveryStatus } from '../models/delivery.models';
import { DeliveryDetailComponent } from './delivery-detail.component';

@Component({
    selector: 'app-delivery-list',
    standalone: true,
    imports: [CommonModule, UyteckTable, DialogModule, ButtonModule, DeliveryDetailComponent],
    template: `
        <div class="card p-4">
            <uyteck-table
                [columns]="columns"
                [data]="items()"
                [config]="tableConfig()"
                [loading]="loading()"
                menuUrl="/deliveries"
                (onLazyLoad)="onLazyLoad($event)"
                (onRowEdit)="viewDelivery($event)"
            />
        </div>

        <p-dialog
            [(visible)]="showDetail"
            [header]="selected ? ('Delivery: ' + selected!.orderNumber) : 'Delivery Detail'"
            [modal]="true"
            [style]="{width: '620px'}"
            [draggable]="false"
            (onHide)="selected = null"
        >
            @if (showDetail && selected) {
                <app-delivery-detail [delivery]="selected!" (updated)="onUpdated()" />
            }
        </p-dialog>
    `
})
export class DeliveryListComponent implements OnInit {
    private deliverySvc = inject(DeliveryService);

    items    = signal<DeliveryDto[]>([]);
    loading  = signal(true);
    showDetail = false;
    selected: DeliveryDto | null = null;

    private currentFilter: DeliveryFilterDto = {
        page: 1, pageSize: 10, sortField: 'createdAt', sortOrder: -1
    };

    private static readonly STATUS_SEVERITY: Record<DeliveryStatus, 'success' | 'info' | 'warn' | 'danger' | 'secondary'> = {
        PENDING:    'secondary',
        ASSIGNED:   'info',
        PICKED_UP:  'info',
        ON_THE_WAY: 'warn',
        DELIVERED:  'success',
        FAILED:     'danger'
    };

    readonly columns: UyteckColumn[] = [
        { field: 'orderNumber',     header: 'Order Number', sortable: true, minWidth: '140px' },
        { field: 'deliveryAddress', header: 'Address',      minWidth: '220px', hideOnMobile: true },
        {
            field: 'status', header: 'Status', type: 'badge', minWidth: '120px', align: 'center',
            formatter:     (val) => (val as string).replace(/_/g, ' '),
            badgeSeverity: (val) => DeliveryListComponent.STATUS_SEVERITY[val as DeliveryStatus] ?? 'secondary'
        },
        { field: 'deliveryPersonName', header: 'Delivery Person', minWidth: '150px', formatter: (val) => val ?? 'Unassigned' },
        { field: 'deliveryCharge',     header: 'Charge', type: 'currency', currencyCode: 'BDT', align: 'right', minWidth: '110px' }
    ];

    tableConfig = signal<UyteckTableConfig>({
        title:              'Deliveries',
        lazy:               true,
        totalRecords:       0,
        rows:               10,
        rowsPerPageOptions: [10, 25, 50],
        sortField:          'createdAt',
        sortOrder:          -1,
        globalFilter:       false,
        addButton:          false,
        showEditAction:     true,
        showDeleteAction:   false,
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
            sortField: (event.sortField as string) ?? 'createdAt',
            sortOrder: event.sortOrder ?? -1
        };
        this.loadData();
    }

    private loadData(): void {
        this.loading.set(true);
        this.deliverySvc.getPaged(this.currentFilter).subscribe({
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

    viewDelivery(row: DeliveryDto): void {
        this.selected   = row;
        this.showDetail = true;
    }

    onUpdated(): void {
        // Refresh the selected delivery's own data (in place) plus the underlying list.
        if (this.selected) {
            this.deliverySvc.getById(this.selected.id).subscribe({
                next: res => { if (res.success) this.selected = res.data; }
            });
        }
        this.loadData();
    }
}
