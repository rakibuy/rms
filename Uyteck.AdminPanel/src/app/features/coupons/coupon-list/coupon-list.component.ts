import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TableLazyLoadEvent } from 'primeng/table';
import { ConfirmationService } from 'primeng/api';
import { DialogModule } from 'primeng/dialog';
import { UyteckTable } from '@/app/shared/components/uyteck-table/uyteck-table';
import { ConfirmDialogComponent } from '@/app/shared/components/confirm-dialog/confirm-dialog.component';
import { UyteckColumn, UyteckTableConfig } from '@/app/shared/models/table.models';
import { CouponService } from '../services/coupon.service';
import { CouponDto, CouponFilterDto } from '../models/coupon.models';
import { ToastService } from '@/app/core/services/toast.service';
import { CouponFormComponent } from '../coupon-form/coupon-form.component';

@Component({
    selector: 'app-coupon-list',
    standalone: true,
    imports: [CommonModule, UyteckTable, ConfirmDialogComponent, DialogModule, CouponFormComponent],
    providers: [ConfirmationService],
    template: `
        <div class="card p-4">
            <uyteck-table
                [columns]="columns"
                [data]="coupons()"
                [config]="tableConfig()"
                [loading]="loading()"
                menuUrl="/coupons"
                (onLazyLoad)="onLazyLoad($event)"
                (onAddClick)="openForm(null)"
                (onRowEdit)="openForm($event)"
                (onRowDelete)="confirmDelete($event)"
            />
        </div>

        <p-dialog
            [(visible)]="showForm"
            [header]="editingCoupon ? 'Edit Coupon' : 'Add New Coupon'"
            [modal]="true"
            [style]="{width: '620px'}"
            [draggable]="false"
            (onHide)="editingCoupon = null"
        >
            @if (showForm) {
                <app-coupon-form
                    [coupon]="editingCoupon"
                    (saved)="onSaved()"
                    (cancelled)="showForm = false"
                />
            }
        </p-dialog>

        <app-confirm-dialog />
    `
})
export class CouponListComponent implements OnInit {
    private couponSvc  = inject(CouponService);
    private toast      = inject(ToastService);
    private confirmSvc = inject(ConfirmationService);

    coupons  = signal<CouponDto[]>([]);
    loading  = signal(true);
    showForm = false;
    editingCoupon: CouponDto | null = null;

    private currentFilter: CouponFilterDto = {
        page: 1, pageSize: 10, sortField: 'createdAt', sortOrder: -1
    };

    readonly columns: UyteckColumn[] = [
        { field: 'code',          header: 'Code',        sortable: true,  minWidth: '120px' },
        { field: 'discountType',  header: 'Type',        minWidth: '90px' },
        { field: 'discountValue', header: 'Value',       type: 'number', align: 'right', width: '90px' },
        { field: 'promotionType', header: 'Promotion',   minWidth: '110px', hideOnMobile: true },
        { field: 'startDate',     header: 'Start',       type: 'date', dateFormat: 'MMM d, y', minWidth: '110px', hideOnMobile: true },
        { field: 'endDate',       header: 'End',         type: 'date', dateFormat: 'MMM d, y', minWidth: '110px', hideOnMobile: true },
        { field: 'usedCount',     header: 'Used',        type: 'number', align: 'right', width: '80px' },
        {
            field: 'isActive', header: 'Status', type: 'badge', minWidth: '100px', align: 'center',
            formatter:     (val) => val ? 'Active' : 'Inactive',
            badgeSeverity: (val) => val ? 'success' : 'danger'
        }
    ];

    tableConfig = signal<UyteckTableConfig>({
        title:              'Coupons',
        lazy:               true,
        totalRecords:       0,
        rows:               10,
        rowsPerPageOptions: [10, 25, 50],
        sortField:          'createdAt',
        sortOrder:          -1,
        globalFilter:       false,
        addButton:          true,
        addButtonLabel:     'Add Coupon',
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
            sortField: (event.sortField as string) ?? 'createdAt',
            sortOrder: event.sortOrder ?? -1
        };
        this.loadData();
    }

    private loadData(): void {
        this.loading.set(true);
        this.couponSvc.getPaged(this.currentFilter).subscribe({
            next: res => {
                if (res.success) {
                    this.coupons.set(res.data.items);
                    this.tableConfig.update(c => ({ ...c, totalRecords: res.data.totalCount }));
                }
                this.loading.set(false);
            },
            error: () => this.loading.set(false)
        });
    }

    openForm(coupon: CouponDto | null): void {
        this.editingCoupon = coupon;
        this.showForm      = true;
    }

    onSaved(): void {
        const wasEditing = !!this.editingCoupon;
        this.showForm      = false;
        this.editingCoupon = null;
        this.toast.success(wasEditing ? 'Coupon updated successfully.' : 'Coupon created successfully.');
        this.loadData();
    }

    confirmDelete(coupon: CouponDto): void {
        this.confirmSvc.confirm({
            message:  `Are you sure you want to delete coupon <strong>${coupon.code}</strong>?`,
            header:   'Confirm Delete',
            icon:     'pi pi-exclamation-triangle',
            acceptLabel: 'Delete',
            rejectLabel: 'Cancel',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => this.deleteCoupon(coupon.id)
        });
    }

    private deleteCoupon(id: number): void {
        this.couponSvc.delete(id).subscribe({
            next: res => {
                if (res.success) { this.toast.success('Coupon deleted.'); this.loadData(); }
                else this.toast.error(res.message);
            },
            error: () => this.toast.error('Delete failed.')
        });
    }
}
