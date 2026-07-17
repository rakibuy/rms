// ============================================================
// print-job-list.component.ts – read-only audit view, no create/edit/delete.
// No real printer hardware exists in this build — "Sent" means "successfully queued and logged".
// ============================================================
import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TableLazyLoadEvent } from 'primeng/table';
import { UyteckTable } from '@/app/shared/components/uyteck-table/uyteck-table';
import { UyteckColumn, UyteckTableConfig } from '@/app/shared/models/table.models';
import { PrintJobService } from '../services/print-job.service';
import { PrintJobDto, PrintJobFilterDto } from '../models/print-job.models';

@Component({
    selector: 'app-print-job-list',
    standalone: true,
    imports: [CommonModule, UyteckTable],
    template: `
        <div class="card p-4">
            <p class="text-sm text-muted-color mb-3">
                Audit trail of print jobs created at kitchen-ticket and receipt trigger points. No physical
                printer hardware is connected in this environment — "Sent" means the job was successfully
                queued and logged, not physically printed.
            </p>
            <uyteck-table
                [columns]="columns"
                [data]="items()"
                [config]="tableConfig()"
                [loading]="loading()"
                menuUrl="/print-jobs"
                (onLazyLoad)="onLazyLoad($event)"
            />
        </div>
    `
})
export class PrintJobListComponent implements OnInit {
    private printJobSvc = inject(PrintJobService);

    items   = signal<PrintJobDto[]>([]);
    loading = signal(true);

    private currentFilter: PrintJobFilterDto = {
        page: 1, pageSize: 10, sortField: 'createdAt', sortOrder: -1
    };

    readonly columns: UyteckColumn[] = [
        {
            field: 'documentType', header: 'Document Type', minWidth: '140px', align: 'center', type: 'badge',
            formatter: (val) => val.replace('_', ' ')
        },
        { field: 'referenceType', header: 'Reference', minWidth: '100px',
            formatter: (val, row) => `${val} #${row.referenceId}` },
        { field: 'printerName', header: 'Printer', minWidth: '140px',
            formatter: (val) => val ?? 'Unrouted' },
        {
            field: 'status', header: 'Status', type: 'badge', minWidth: '100px', align: 'center',
            badgeSeverity: (val) => val === 'SENT' ? 'success' : val === 'FAILED' ? 'danger' : 'info'
        },
        { field: 'createdAt', header: 'Created', type: 'date', minWidth: '150px' }
    ];

    tableConfig = signal<UyteckTableConfig>({
        title:              'Print Jobs',
        lazy:               true,
        totalRecords:       0,
        rows:               10,
        rowsPerPageOptions: [10, 25, 50],
        sortField:          'createdAt',
        sortOrder:          -1,
        globalFilter:       false,
        addButton:          false,
        showEditAction:     false,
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
        this.printJobSvc.getPaged(this.currentFilter).subscribe({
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
}
