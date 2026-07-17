import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TableLazyLoadEvent } from 'primeng/table';
import { DialogModule } from 'primeng/dialog';
import { ButtonModule } from 'primeng/button';
import { UyteckTable } from '@/app/shared/components/uyteck-table/uyteck-table';
import { UyteckColumn, UyteckTableConfig } from '@/app/shared/models/table.models';
import { PayrollService } from '../services/payroll.service';
import { PayrollDto, PayrollFilterDto } from '../models/payroll.models';
import { ToastService } from '@/app/core/services/toast.service';
import { PayrollGenerateComponent } from '../payroll-generate/payroll-generate.component';

const MONTH_NAMES = ['', 'Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];

@Component({
    selector: 'app-payroll-list',
    standalone: true,
    imports: [CommonModule, UyteckTable, DialogModule, ButtonModule, PayrollGenerateComponent],
    template: `
        <div class="card p-4">
            <div class="flex justify-end mb-3">
                <p-button label="Generate Payroll" icon="pi pi-cog" (onClick)="showGenerate = true" />
            </div>

            <uyteck-table
                [columns]="columns"
                [data]="items()"
                [config]="tableConfig()"
                [loading]="loading()"
                menuUrl="/payroll"
                (onLazyLoad)="onLazyLoad($event)"
                (onRowSelect)="onRowSelect($event)"
                (onRowUnselect)="selected = null"
            />

            @if (selected) {
                <div class="flex justify-end gap-2 mt-3">
                    @if (selected!.status === 'DRAFT') {
                        <p-button label="Approve" icon="pi pi-check" severity="success"
                                  [loading]="acting() === 'approve'" (onClick)="approve()" />
                    }
                    @if (selected!.status === 'APPROVED') {
                        <p-button label="Mark Paid" icon="pi pi-money-bill" severity="success"
                                  [loading]="acting() === 'markPaid'" (onClick)="markPaid()" />
                    }
                </div>
            }
        </div>

        <p-dialog
            [(visible)]="showGenerate"
            header="Generate Payroll"
            [modal]="true"
            [style]="{width: '480px'}"
            [draggable]="false"
        >
            @if (showGenerate) {
                <app-payroll-generate
                    (saved)="onGenerated()"
                    (cancelled)="showGenerate = false"
                />
            }
        </p-dialog>
    `
})
export class PayrollListComponent implements OnInit {
    private payrollSvc = inject(PayrollService);
    private toast      = inject(ToastService);

    items    = signal<PayrollDto[]>([]);
    loading  = signal(true);
    showGenerate = false;
    selected: PayrollDto | null = null;
    acting = signal<'approve' | 'markPaid' | null>(null);

    private currentFilter: PayrollFilterDto = {
        page: 1, pageSize: 10, sortField: 'periodYear', sortOrder: -1
    };

    readonly columns: UyteckColumn[] = [
        { field: 'employeeCode', header: 'Code',     minWidth: '100px' },
        { field: 'employeeName', header: 'Employee', sortable: true, minWidth: '160px' },
        {
            field: 'periodMonth', header: 'Period', minWidth: '110px',
            formatter: (val, row) => `${MONTH_NAMES[val] ?? val} ${row.periodYear}`
        },
        { field: 'basicSalary',    header: 'Basic',    type: 'currency', currencyCode: 'BDT', align: 'right', minWidth: '110px', hideOnMobile: true },
        { field: 'overtimeAmount', header: 'Overtime', type: 'currency', currencyCode: 'BDT', align: 'right', minWidth: '110px', hideOnMobile: true },
        { field: 'deductions',     header: 'Deductions', type: 'currency', currencyCode: 'BDT', align: 'right', minWidth: '110px', hideOnMobile: true },
        { field: 'bonus',          header: 'Bonus',    type: 'currency', currencyCode: 'BDT', align: 'right', minWidth: '110px', hideOnMobile: true },
        { field: 'netSalary',      header: 'Net Salary', type: 'currency', currencyCode: 'BDT', align: 'right', minWidth: '130px' },
        {
            field: 'status', header: 'Status', type: 'badge', minWidth: '110px', align: 'center',
            badgeSeverity: (val) => {
                switch (val) {
                    case 'PAID': return 'success';
                    case 'APPROVED': return 'info';
                    case 'DRAFT':
                    default: return 'warn';
                }
            }
        }
    ];

    tableConfig = signal<UyteckTableConfig>({
        title:              'Payroll',
        lazy:               true,
        totalRecords:       0,
        rows:               10,
        rowsPerPageOptions: [10, 25, 50],
        sortField:          'periodYear',
        sortOrder:          -1,
        globalFilter:       false,
        showEditAction:     false,
        showDeleteAction:   false,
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
            sortField: (event.sortField as string) ?? 'periodYear',
            sortOrder: event.sortOrder ?? -1
        };
        this.loadData();
    }

    private loadData(): void {
        this.loading.set(true);
        this.payrollSvc.getPaged(this.currentFilter).subscribe({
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

    onRowSelect(row: PayrollDto): void {
        this.selected = row;
    }

    onGenerated(): void {
        this.showGenerate = false;
        this.loadData();
    }

    approve(): void {
        if (!this.selected) return;
        this.acting.set('approve');
        this.payrollSvc.approve(this.selected.id).subscribe({
            next: res => {
                if (res.success) { this.toast.success('Payroll approved.'); this.selected = null; this.loadData(); }
                else this.toast.error(res.message);
                this.acting.set(null);
            },
            error: () => { this.toast.error('Approve failed.'); this.acting.set(null); }
        });
    }

    markPaid(): void {
        if (!this.selected) return;
        this.acting.set('markPaid');
        this.payrollSvc.markPaid(this.selected.id).subscribe({
            next: res => {
                if (res.success) { this.toast.success('Payroll marked as paid.'); this.selected = null; this.loadData(); }
                else this.toast.error(res.message);
                this.acting.set(null);
            },
            error: () => { this.toast.error('Mark paid failed.'); this.acting.set(null); }
        });
    }
}
