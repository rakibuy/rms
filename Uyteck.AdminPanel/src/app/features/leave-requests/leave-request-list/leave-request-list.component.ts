import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TableLazyLoadEvent } from 'primeng/table';
import { ConfirmationService } from 'primeng/api';
import { DialogModule } from 'primeng/dialog';
import { ButtonModule } from 'primeng/button';
import { UyteckTable } from '@/app/shared/components/uyteck-table/uyteck-table';
import { ConfirmDialogComponent } from '@/app/shared/components/confirm-dialog/confirm-dialog.component';
import { UyteckColumn, UyteckTableConfig } from '@/app/shared/models/table.models';
import { LeaveRequestService } from '../services/leave-request.service';
import { LeaveRequestDto, LeaveRequestFilterDto } from '../models/leave-request.models';
import { ToastService } from '@/app/core/services/toast.service';
import { LeaveRequestFormComponent } from '../leave-request-form/leave-request-form.component';

@Component({
    selector: 'app-leave-request-list',
    standalone: true,
    imports: [CommonModule, UyteckTable, ConfirmDialogComponent, DialogModule, ButtonModule, LeaveRequestFormComponent],
    providers: [ConfirmationService],
    template: `
        <div class="card p-4">
            <uyteck-table
                [columns]="columns"
                [data]="items()"
                [config]="tableConfig()"
                [loading]="loading()"
                menuUrl="/leave-requests"
                (onLazyLoad)="onLazyLoad($event)"
                (onAddClick)="openForm()"
                (onRowDelete)="confirmCancel($event)"
                (onRowSelect)="onRowSelect($event)"
                (onRowUnselect)="selected = null"
            />

            @if (selected && selected!.status === 'PENDING') {
                <div class="flex justify-end gap-2 mt-3">
                    <p-button label="Approve" icon="pi pi-check" severity="success"
                              [loading]="acting() === 'approve'" (onClick)="approve()" />
                    <p-button label="Reject" icon="pi pi-times" severity="danger" [outlined]="true"
                              [loading]="acting() === 'reject'" (onClick)="reject()" />
                </div>
            }
        </div>

        <p-dialog
            [(visible)]="showForm"
            header="New Leave Request"
            [modal]="true"
            [style]="{width: '520px'}"
            [draggable]="false"
        >
            @if (showForm) {
                <app-leave-request-form
                    (saved)="onSaved()"
                    (cancelled)="showForm = false"
                />
            }
        </p-dialog>

        <app-confirm-dialog />
    `
})
export class LeaveRequestListComponent implements OnInit {
    private leaveSvc    = inject(LeaveRequestService);
    private toast       = inject(ToastService);
    private confirmSvc  = inject(ConfirmationService);

    items    = signal<LeaveRequestDto[]>([]);
    loading  = signal(true);
    showForm = false;
    selected: LeaveRequestDto | null = null;
    acting = signal<'approve' | 'reject' | null>(null);

    private currentFilter: LeaveRequestFilterDto = {
        page: 1, pageSize: 10, sortField: 'createdAt', sortOrder: -1
    };

    readonly columns: UyteckColumn[] = [
        { field: 'employeeCode', header: 'Code',     minWidth: '100px' },
        { field: 'employeeName', header: 'Employee', sortable: true, minWidth: '160px' },
        { field: 'leaveType',    header: 'Type',      minWidth: '100px' },
        { field: 'startDate',    header: 'Start',     type: 'date', minWidth: '110px' },
        { field: 'endDate',      header: 'End',       type: 'date', minWidth: '110px' },
        { field: 'reason',       header: 'Reason',    minWidth: '160px', hideOnMobile: true },
        {
            field: 'status', header: 'Status', type: 'badge', minWidth: '110px', align: 'center',
            badgeSeverity: (val) => {
                switch (val) {
                    case 'APPROVED': return 'success';
                    case 'REJECTED': return 'danger';
                    case 'CANCELLED': return 'secondary';
                    case 'PENDING':
                    default: return 'warn';
                }
            }
        }
    ];

    tableConfig = signal<UyteckTableConfig>({
        title:              'Leave Requests',
        lazy:               true,
        totalRecords:       0,
        rows:               10,
        rowsPerPageOptions: [10, 25, 50],
        sortField:          'createdAt',
        sortOrder:          -1,
        globalFilter:       false,
        addButton:          true,
        addButtonLabel:     'New Leave Request',
        showEditAction:     false,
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
            sortField: (event.sortField as string) ?? 'createdAt',
            sortOrder: event.sortOrder ?? -1
        };
        this.loadData();
    }

    private loadData(): void {
        this.loading.set(true);
        this.leaveSvc.getPaged(this.currentFilter).subscribe({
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

    onRowSelect(row: LeaveRequestDto): void {
        this.selected = row;
    }

    openForm(): void {
        this.showForm = true;
    }

    onSaved(): void {
        this.showForm = false;
        this.toast.success('Leave request submitted.');
        this.loadData();
    }

    approve(): void {
        if (!this.selected) return;
        this.acting.set('approve');
        this.leaveSvc.approve(this.selected.id).subscribe({
            next: res => {
                if (res.success) { this.toast.success('Leave request approved.'); this.selected = null; this.loadData(); }
                else this.toast.error(res.message);
                this.acting.set(null);
            },
            error: () => { this.toast.error('Approve failed.'); this.acting.set(null); }
        });
    }

    reject(): void {
        if (!this.selected) return;
        this.acting.set('reject');
        this.leaveSvc.reject(this.selected.id).subscribe({
            next: res => {
                if (res.success) { this.toast.success('Leave request rejected.'); this.selected = null; this.loadData(); }
                else this.toast.error(res.message);
                this.acting.set(null);
            },
            error: () => { this.toast.error('Reject failed.'); this.acting.set(null); }
        });
    }

    confirmCancel(item: LeaveRequestDto): void {
        this.confirmSvc.confirm({
            message:  `Are you sure you want to cancel this leave request for <strong>${item.employeeName}</strong>?`,
            header:   'Confirm Cancel',
            icon:     'pi pi-exclamation-triangle',
            acceptLabel: 'Cancel Request',
            rejectLabel: 'Back',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => this.cancelItem(item.id)
        });
    }

    private cancelItem(id: number): void {
        this.leaveSvc.cancel(id).subscribe({
            next: res => {
                if (res.success) { this.toast.success('Leave request cancelled.'); this.loadData(); }
                else this.toast.error(res.message);
            },
            error: () => this.toast.error('Cancel failed.')
        });
    }
}
