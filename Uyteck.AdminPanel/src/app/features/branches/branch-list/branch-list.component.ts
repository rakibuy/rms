import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { TableLazyLoadEvent } from 'primeng/table';
import { ConfirmationService } from 'primeng/api';
import { DialogModule } from 'primeng/dialog';
import { UyteckTable } from '@/app/shared/components/uyteck-table/uyteck-table';
import { ConfirmDialogComponent } from '@/app/shared/components/confirm-dialog/confirm-dialog.component';
import { UyteckColumn, UyteckTableConfig } from '@/app/shared/models/table.models';
import { BranchService } from '../services/branch.service';
import { BranchDto, BranchFilterDto } from '../models/branch.models';
import { ToastService } from '@/app/core/services/toast.service';
import { BranchFormComponent } from '../branch-form/branch-form.component';

@Component({
    selector: 'app-branch-list',
    standalone: true,
    imports: [
        CommonModule, RouterModule, UyteckTable,
        ConfirmDialogComponent, DialogModule, BranchFormComponent
    ],
    providers: [ConfirmationService],
    template: `
        <div class="card p-4">
            <uyteck-table
                [columns]="columns"
                [data]="branches()"
                [config]="tableConfig()"
                [loading]="loading()"
                menuUrl="/branches"
                (onLazyLoad)="onLazyLoad($event)"
                (onAddClick)="openForm(null)"
                (onRowEdit)="openForm($event)"
                (onRowDelete)="confirmDelete($event)"
            />
        </div>

        <p-dialog
            [(visible)]="showForm"
            [header]="editingBranch ? 'Edit Branch' : 'Add New Branch'"
            [modal]="true"
            [style]="{width: '560px'}"
            [draggable]="false"
            (onHide)="editingBranch = null"
        >
            @if (showForm) {
                <app-branch-form
                    [branch]="editingBranch"
                    (saved)="onSaved()"
                    (cancelled)="showForm = false"
                />
            }
        </p-dialog>

        <app-confirm-dialog />
    `
})
export class BranchListComponent implements OnInit {
    private branchSvc  = inject(BranchService);
    private toast      = inject(ToastService);
    private confirmSvc = inject(ConfirmationService);

    branches = signal<BranchDto[]>([]);
    loading  = signal(true);
    showForm = false;
    editingBranch: BranchDto | null = null;

    private currentFilter: BranchFilterDto = {
        page: 1, pageSize: 10, sortField: 'name', sortOrder: 1
    };

    readonly columns: UyteckColumn[] = [
        { field: 'name',        header: 'Name',        sortable: true,  minWidth: '160px' },
        { field: 'code',        header: 'Code',        sortable: true,  minWidth: '100px' },
        { field: 'address',     header: 'Address',     minWidth: '180px', hideOnMobile: true },
        { field: 'phone',       header: 'Phone',       minWidth: '120px', hideOnMobile: true },
        { field: 'managerName', header: 'Manager',     minWidth: '140px' },
        {
            field: 'isActive', header: 'Status', type: 'badge', minWidth: '100px', align: 'center',
            formatter:    (val) => val ? 'Active' : 'Inactive',
            badgeSeverity: (val) => val ? 'success' : 'danger'
        }
    ];

    tableConfig = signal<UyteckTableConfig>({
        title:              'Branches',
        lazy:               true,
        totalRecords:       0,
        rows:               10,
        rowsPerPageOptions: [10, 25, 50],
        sortField:          'name',
        sortOrder:          1,
        globalFilter:       false,
        addButton:          true,
        addButtonLabel:     'Add Branch',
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
            sortField: (event.sortField as string) ?? 'name',
            sortOrder: event.sortOrder ?? 1
        };
        this.loadData();
    }

    private loadData(): void {
        this.loading.set(true);
        this.branchSvc.getPaged(this.currentFilter).subscribe({
            next: res => {
                if (res.success) {
                    this.branches.set(res.data.items);
                    this.tableConfig.update(c => ({ ...c, totalRecords: res.data.totalCount }));
                }
                this.loading.set(false);
            },
            error: () => this.loading.set(false)
        });
    }

    openForm(branch: BranchDto | null): void {
        this.editingBranch = branch;
        this.showForm      = true;
    }

    onSaved(): void {
        const wasEditing = !!this.editingBranch;
        this.showForm     = false;
        this.editingBranch = null;
        this.toast.success(wasEditing ? 'Branch updated successfully.' : 'Branch created successfully.');
        this.loadData();
    }

    confirmDelete(branch: BranchDto): void {
        this.confirmSvc.confirm({
            message:  `Are you sure you want to delete branch <strong>${branch.name}</strong>?`,
            header:   'Confirm Delete',
            icon:     'pi pi-exclamation-triangle',
            acceptLabel: 'Delete',
            rejectLabel: 'Cancel',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => this.deleteBranch(branch.id)
        });
    }

    private deleteBranch(id: number): void {
        this.branchSvc.delete(id).subscribe({
            next: res => {
                if (res.success) { this.toast.success('Branch deleted.'); this.loadData(); }
                else this.toast.error(res.message);
            },
            error: () => this.toast.error('Delete failed.')
        });
    }
}
