import { Component, inject, OnInit, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { TableLazyLoadEvent } from 'primeng/table';
import { ConfirmationService } from 'primeng/api';
import { DialogModule } from 'primeng/dialog';
import { SelectModule } from 'primeng/select';
import { ButtonModule } from 'primeng/button';
import { TagModule } from 'primeng/tag';
import { UyteckTable } from '@/app/shared/components/uyteck-table/uyteck-table';
import { ConfirmDialogComponent } from '@/app/shared/components/confirm-dialog/confirm-dialog.component';
import { UyteckColumn, UyteckTableConfig } from '@/app/shared/models/table.models';
import { ReservationService } from '../services/reservation.service';
import { ReservationDto, ReservationFilterDto, ReservationStatus } from '../models/reservation.models';
import { BranchService } from '@/app/features/branches/services/branch.service';
import { BranchDto } from '@/app/features/branches/models/branch.models';
import { ToastService } from '@/app/core/services/toast.service';
import { AuthService } from '@/app/core/services/auth.service';
import { ReservationFormComponent } from '../reservation-form/reservation-form.component';

@Component({
    selector: 'app-reservation-list',
    standalone: true,
    imports: [
        CommonModule, RouterModule, FormsModule, UyteckTable,
        ConfirmDialogComponent, DialogModule, SelectModule, ButtonModule, TagModule, ReservationFormComponent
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
                [data]="reservations()"
                [config]="tableConfig()"
                [loading]="loading()"
                menuUrl="/reservations"
                [(selectedRows)]="selectedRows"
                (onLazyLoad)="onLazyLoad($event)"
                (onAddClick)="openForm(null)"
                (onRowEdit)="openForm($event)"
                (onRowDelete)="confirmDelete($event)"
                (onRowSelect)="onRowSelect($event)"
                (onRowUnselect)="selectedReservation = null"
            />

            @if (selectedReservation && canManage()) {
                <div class="flex flex-wrap items-center gap-2 mt-3 p-3 rounded-md border border-surface-200 dark:border-surface-700 bg-surface-50 dark:bg-surface-900">
                    <span class="text-sm text-surface-600 dark:text-surface-300">
                        Selected: <strong class="text-primary">{{ selectedReservation.customerName }}</strong>
                        <p-tag class="ml-2" [value]="selectedReservation.status" [severity]="statusSeverity(selectedReservation.status)" />
                    </span>
                    <div class="flex-1"></div>
                    <p-button label="Confirm" icon="pi pi-check" size="small" [outlined]="true"
                              [disabled]="selectedReservation.status !== 'PENDING'" (onClick)="setStatus('CONFIRMED')" />
                    <p-button label="Mark Arrived" icon="pi pi-sign-in" size="small" [outlined]="true"
                              [disabled]="!(selectedReservation.status === 'PENDING' || selectedReservation.status === 'CONFIRMED')"
                              (onClick)="setStatus('ARRIVED')" />
                    <p-button label="No Show" icon="pi pi-eye-slash" size="small" severity="warn" [outlined]="true"
                              [disabled]="selectedReservation.status === 'ARRIVED' || selectedReservation.status === 'CANCELLED' || selectedReservation.status === 'NO_SHOW'"
                              (onClick)="setStatus('NO_SHOW')" />
                    <p-button label="Cancel" icon="pi pi-times" size="small" severity="danger" [outlined]="true"
                              [disabled]="selectedReservation.status === 'ARRIVED' || selectedReservation.status === 'CANCELLED' || selectedReservation.status === 'NO_SHOW'"
                              (onClick)="setStatus('CANCELLED')" />
                </div>
            }
        </div>

        <p-dialog
            [(visible)]="showForm"
            [header]="editingReservation ? 'Edit Reservation' : 'Add New Reservation'"
            [modal]="true"
            [style]="{width: '560px'}"
            [draggable]="false"
            (onHide)="editingReservation = null"
        >
            @if (showForm) {
                <app-reservation-form
                    [reservation]="editingReservation"
                    (saved)="onSaved()"
                    (cancelled)="showForm = false"
                />
            }
        </p-dialog>

        <app-confirm-dialog />
    `
})
export class ReservationListComponent implements OnInit {
    private reservationSvc = inject(ReservationService);
    private branchSvc      = inject(BranchService);
    private toast          = inject(ToastService);
    private confirmSvc     = inject(ConfirmationService);
    private authSvc        = inject(AuthService);

    reservations = signal<ReservationDto[]>([]);
    loading      = signal(true);
    showForm     = false;
    editingReservation: ReservationDto | null = null;
    branchOptions = signal<BranchDto[]>([]);
    branchFilter: number | null = null;

    selectedRows: ReservationDto[] = [];
    selectedReservation: ReservationDto | null = null;

    canManage = computed(() => this.authSvc.hasPermission('/reservations', 'UPDATE'));

    private currentFilter: ReservationFilterDto = {
        page: 1, pageSize: 10, sortField: 'reservationDateTime', sortOrder: -1
    };

    readonly columns: UyteckColumn[] = [
        { field: 'customerName',        header: 'Customer Name', sortable: true, minWidth: '160px' },
        { field: 'phone',               header: 'Phone',         minWidth: '130px' },
        { field: 'reservationDateTime', header: 'Date / Time',   sortable: true, type: 'date', dateFormat: 'dd MMM yyyy, hh:mm a', minWidth: '160px' },
        { field: 'guests',              header: 'Guests',        sortable: true, minWidth: '90px', align: 'center' },
        { field: 'branchName',          header: 'Branch',        minWidth: '140px', hideOnMobile: true },
        {
            field: 'status', header: 'Status', type: 'badge', minWidth: '120px', align: 'center',
            formatter:     (val) => this.statusLabel(val),
            badgeSeverity: (val) => this.statusSeverity(val)
        }
    ];

    tableConfig = signal<UyteckTableConfig>({
        title:              'Reservations',
        lazy:               true,
        totalRecords:       0,
        rows:               10,
        rowsPerPageOptions: [10, 25, 50],
        sortField:          'reservationDateTime',
        sortOrder:          -1,
        globalFilter:       false,
        addButton:          true,
        addButtonLabel:     'Add Reservation',
        showEditAction:     true,
        showDeleteAction:   true,
        striped:            true,
        selectionMode:      'single'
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
            sortField: (event.sortField as string) ?? 'reservationDateTime',
            sortOrder: event.sortOrder ?? -1
        };
        this.loadData();
    }

    private loadData(): void {
        this.loading.set(true);
        this.reservationSvc.getPaged(this.currentFilter).subscribe({
            next: res => {
                if (res.success) {
                    this.reservations.set(res.data.items);
                    this.tableConfig.update(c => ({ ...c, totalRecords: res.data.totalCount }));
                }
                this.loading.set(false);
            },
            error: () => this.loading.set(false)
        });
    }

    onRowSelect(row: ReservationDto): void {
        this.selectedReservation = row;
    }

    openForm(reservation: ReservationDto | null): void {
        this.editingReservation = reservation;
        this.showForm           = true;
    }

    onSaved(): void {
        const wasEditing = !!this.editingReservation;
        this.showForm           = false;
        this.editingReservation = null;
        this.toast.success(wasEditing ? 'Reservation updated successfully.' : 'Reservation created successfully.');
        this.loadData();
    }

    confirmDelete(reservation: ReservationDto): void {
        this.confirmSvc.confirm({
            message:  `Are you sure you want to delete the reservation for <strong>${reservation.customerName}</strong>?`,
            header:   'Confirm Delete',
            icon:     'pi pi-exclamation-triangle',
            acceptLabel: 'Delete',
            rejectLabel: 'Cancel',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => this.deleteReservation(reservation.id)
        });
    }

    private deleteReservation(id: number): void {
        this.reservationSvc.delete(id).subscribe({
            next: res => {
                if (res.success) {
                    this.toast.success('Reservation deleted.');
                    if (this.selectedReservation?.id === id) this.selectedReservation = null;
                    this.loadData();
                } else this.toast.error(res.message);
            },
            error: () => this.toast.error('Delete failed.')
        });
    }

    setStatus(status: ReservationStatus): void {
        if (!this.selectedReservation) return;
        this.reservationSvc.updateStatus(this.selectedReservation.id, { status }).subscribe({
            next: res => {
                if (res.success) {
                    this.toast.success('Reservation status updated.');
                    this.selectedReservation = null;
                    this.loadData();
                } else {
                    this.toast.error(res.message);
                }
            },
            error: () => this.toast.error('Status update failed.')
        });
    }

    statusLabel(val: ReservationStatus): string {
        switch (val) {
            case 'PENDING':   return 'Pending';
            case 'CONFIRMED': return 'Confirmed';
            case 'ARRIVED':   return 'Arrived';
            case 'CANCELLED': return 'Cancelled';
            case 'NO_SHOW':   return 'No Show';
            default:          return val;
        }
    }

    statusSeverity(val: ReservationStatus): 'success' | 'warn' | 'danger' | 'info' | 'secondary' {
        switch (val) {
            case 'PENDING':   return 'warn';
            case 'CONFIRMED': return 'info';
            case 'ARRIVED':   return 'success';
            case 'CANCELLED': return 'danger';
            case 'NO_SHOW':   return 'secondary';
            default:          return 'secondary';
        }
    }
}
