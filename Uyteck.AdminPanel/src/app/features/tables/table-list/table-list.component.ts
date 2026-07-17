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
import { TableService } from '../services/table.service';
import { RestaurantTableDto, TableFilterDto, TableStatus } from '../models/table.models';
import { BranchService } from '@/app/features/branches/services/branch.service';
import { BranchDto } from '@/app/features/branches/models/branch.models';
import { ToastService } from '@/app/core/services/toast.service';
import { AuthService } from '@/app/core/services/auth.service';
import { TableFormComponent } from '../table-form/table-form.component';
import { environment } from '@/environments/environment';
import { API } from '@/app/core/constants/api-endpoints';

@Component({
    selector: 'app-table-list',
    standalone: true,
    imports: [
        CommonModule, RouterModule, FormsModule, UyteckTable,
        ConfirmDialogComponent, DialogModule, SelectModule, ButtonModule, TagModule, TableFormComponent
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
                [data]="tables()"
                [config]="tableConfig()"
                [loading]="loading()"
                menuUrl="/tables"
                [(selectedRows)]="selectedRows"
                (onLazyLoad)="onLazyLoad($event)"
                (onAddClick)="openForm(null)"
                (onRowEdit)="openForm($event)"
                (onRowDelete)="confirmDelete($event)"
                (onRowSelect)="onRowSelect($event)"
                (onRowUnselect)="selectedTable = null"
            />

            @if (selectedTable && canManage()) {
                <div class="flex items-center gap-2 mt-3 p-3 rounded-md border border-surface-200 dark:border-surface-700 bg-surface-50 dark:bg-surface-900">
                    <span class="text-sm text-surface-600 dark:text-surface-300">
                        Selected: <strong class="text-primary">{{ selectedTable.tableNumber }}</strong>
                        <p-tag class="ml-2" [value]="selectedTable.status" [severity]="statusSeverity(selectedTable.status)" />
                    </span>
                    <div class="flex-1"></div>
                    <p-button label="View QR Code" icon="pi pi-qrcode" size="small" [outlined]="true"
                              (onClick)="openQr()" />
                    <p-button label="Merge Into…" icon="pi pi-sitemap" size="small" [outlined]="true"
                              [disabled]="!!selectedTable.mergedIntoTableId" (onClick)="openMerge()" />
                    <p-button label="Split" icon="pi pi-arrows-h" size="small" [outlined]="true"
                              [disabled]="!selectedTable.mergedIntoTableId" (onClick)="doSplit()" />
                    <p-button label="Transfer To…" icon="pi pi-arrow-right-arrow-left" size="small" [outlined]="true"
                              (onClick)="openTransfer()" />
                </div>
            }
        </div>

        <p-dialog
            [(visible)]="showQrDialog"
            [header]="'QR Code — Table ' + (selectedTable?.tableNumber ?? '')"
            [modal]="true"
            [style]="{width: '360px'}"
            [draggable]="false"
        >
            @if (showQrDialog && selectedTable) {
                <div class="flex flex-col items-center gap-3">
                    <img [src]="qrImageUrl(selectedTable.id)" alt="Table QR code" class="w-64 h-64 border border-surface-200 dark:border-surface-700 rounded-md" />
                    <p class="text-sm text-muted-color text-center">
                        Customers scan this to open the digital menu for Table {{ selectedTable.tableNumber }}.
                    </p>
                    <a [href]="qrImageUrl(selectedTable.id)" [download]="'table-' + selectedTable.tableNumber + '-qr.png'" class="w-full">
                        <p-button label="Download" icon="pi pi-download" styleClass="w-full" [outlined]="true" />
                    </a>
                </div>
            }
        </p-dialog>

        <p-dialog
            [(visible)]="showForm"
            [header]="editingTable ? 'Edit Table' : 'Add New Table'"
            [modal]="true"
            [style]="{width: '520px'}"
            [draggable]="false"
            (onHide)="editingTable = null"
        >
            @if (showForm) {
                <app-table-form
                    [table]="editingTable"
                    (saved)="onSaved()"
                    (cancelled)="showForm = false"
                />
            }
        </p-dialog>

        <p-dialog
            [(visible)]="showTargetDialog"
            [header]="targetMode === 'merge' ? 'Merge Table Into…' : 'Transfer Table To…'"
            [modal]="true"
            [style]="{width: '420px'}"
            [draggable]="false"
        >
            @if (showTargetDialog) {
                <div class="flex flex-col gap-4 pt-2">
                    <div>
                        <label class="block text-sm font-medium mb-1">Target Table</label>
                        <p-select
                            [options]="targetOptions()"
                            [(ngModel)]="targetTableId"
                            optionLabel="tableNumber"
                            optionValue="id"
                            placeholder="Select an available table"
                            styleClass="w-full"
                            [filter]="true"
                            filterBy="tableNumber"
                        />
                        @if (targetOptions().length === 0) {
                            <small class="text-muted-color text-xs">No other available tables in this branch.</small>
                        }
                    </div>
                    <div class="flex justify-end gap-2 pt-2 border-t border-surface-200 dark:border-surface-700">
                        <p-button label="Cancel" severity="secondary" [outlined]="true" (onClick)="showTargetDialog = false" />
                        <p-button [label]="targetMode === 'merge' ? 'Merge' : 'Transfer'" icon="pi pi-check"
                                  [disabled]="!targetTableId" [loading]="actionSaving()" (onClick)="confirmTargetAction()" />
                    </div>
                </div>
            }
        </p-dialog>

        <app-confirm-dialog />
    `
})
export class TableListComponent implements OnInit {
    private tableSvc   = inject(TableService);
    private branchSvc  = inject(BranchService);
    private toast      = inject(ToastService);
    private confirmSvc = inject(ConfirmationService);
    private authSvc    = inject(AuthService);

    tables   = signal<RestaurantTableDto[]>([]);
    loading  = signal(true);
    actionSaving = signal(false);
    showForm = false;
    editingTable: RestaurantTableDto | null = null;
    branchOptions = signal<BranchDto[]>([]);
    branchFilter: number | null = null;

    selectedRows: RestaurantTableDto[] = [];
    selectedTable: RestaurantTableDto | null = null;

    showTargetDialog = false;
    targetMode: 'merge' | 'transfer' = 'merge';
    targetTableId: number | null = null;
    targetOptions = signal<RestaurantTableDto[]>([]);

    showQrDialog = false;

    canManage = computed(() => this.authSvc.hasPermission('/tables', 'UPDATE'));

    private currentFilter: TableFilterDto = {
        page: 1, pageSize: 10, sortField: 'tableNumber', sortOrder: 1
    };

    readonly columns: UyteckColumn[] = [
        { field: 'tableNumber', header: 'Table Number', sortable: true, minWidth: '140px' },
        { field: 'capacity',    header: 'Capacity',     sortable: true, minWidth: '100px', align: 'center' },
        { field: 'floor',       header: 'Floor',        minWidth: '100px', hideOnMobile: true },
        { field: 'area',        header: 'Area',         minWidth: '120px', hideOnMobile: true },
        { field: 'branchName',  header: 'Branch',       minWidth: '140px' },
        {
            field: 'status', header: 'Status', type: 'badge', minWidth: '120px', align: 'center',
            formatter:     (val) => this.statusLabel(val),
            badgeSeverity: (val) => this.statusSeverity(val)
        }
    ];

    tableConfig = signal<UyteckTableConfig>({
        title:              'Tables',
        lazy:               true,
        totalRecords:       0,
        rows:               10,
        rowsPerPageOptions: [10, 25, 50],
        sortField:          'tableNumber',
        sortOrder:          1,
        globalFilter:       false,
        addButton:          true,
        addButtonLabel:     'Add Table',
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
            sortField: (event.sortField as string) ?? 'tableNumber',
            sortOrder: event.sortOrder ?? 1
        };
        this.loadData();
    }

    private loadData(): void {
        this.loading.set(true);
        this.tableSvc.getPaged(this.currentFilter).subscribe({
            next: res => {
                if (res.success) {
                    this.tables.set(res.data.items);
                    this.tableConfig.update(c => ({ ...c, totalRecords: res.data.totalCount }));
                }
                this.loading.set(false);
            },
            error: () => this.loading.set(false)
        });
    }

    onRowSelect(row: RestaurantTableDto): void {
        this.selectedTable = row;
    }

    openForm(table: RestaurantTableDto | null): void {
        this.editingTable = table;
        this.showForm     = true;
    }

    onSaved(): void {
        const wasEditing = !!this.editingTable;
        this.showForm     = false;
        this.editingTable = null;
        this.toast.success(wasEditing ? 'Table updated successfully.' : 'Table created successfully.');
        this.loadData();
    }

    confirmDelete(table: RestaurantTableDto): void {
        this.confirmSvc.confirm({
            message:  `Are you sure you want to delete table <strong>${table.tableNumber}</strong>?`,
            header:   'Confirm Delete',
            icon:     'pi pi-exclamation-triangle',
            acceptLabel: 'Delete',
            rejectLabel: 'Cancel',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => this.deleteTable(table.id)
        });
    }

    private deleteTable(id: number): void {
        this.tableSvc.delete(id).subscribe({
            next: res => {
                if (res.success) {
                    this.toast.success('Table deleted.');
                    if (this.selectedTable?.id === id) this.selectedTable = null;
                    this.loadData();
                } else this.toast.error(res.message);
            },
            error: () => this.toast.error('Delete failed.')
        });
    }

    qrImageUrl(tableId: number): string {
        return `${environment.apiBaseUrl}${API.PUBLIC.QR_TABLE(tableId)}`;
    }

    openQr(): void {
        if (!this.selectedTable) return;
        this.showQrDialog = true;
    }

    openMerge(): void {
        if (!this.selectedTable) return;
        this.targetMode = 'merge';
        this.targetTableId = null;
        this.loadTargetOptions();
        this.showTargetDialog = true;
    }

    openTransfer(): void {
        if (!this.selectedTable) return;
        this.targetMode = 'transfer';
        this.targetTableId = null;
        this.loadTargetOptions();
        this.showTargetDialog = true;
    }

    private loadTargetOptions(): void {
        if (!this.selectedTable) return;
        this.tableSvc.getPaged({
            page: 1, pageSize: 200,
            branchId: this.selectedTable.branchId,
            status: 'AVAILABLE'
        }).subscribe({
            next: res => {
                if (res.success) {
                    this.targetOptions.set(res.data.items.filter(t => t.id !== this.selectedTable!.id));
                }
            }
        });
    }

    confirmTargetAction(): void {
        if (!this.selectedTable || !this.targetTableId) return;
        this.actionSaving.set(true);

        const req = this.targetMode === 'merge'
            ? this.tableSvc.merge(this.selectedTable.id, { targetTableId: this.targetTableId })
            : this.tableSvc.transfer(this.selectedTable.id, { toTableId: this.targetTableId });

        req.subscribe({
            next: res => {
                this.actionSaving.set(false);
                if (res.success) {
                    this.toast.success(this.targetMode === 'merge' ? 'Tables merged.' : 'Table transferred.');
                    this.showTargetDialog = false;
                    this.selectedTable = null;
                    this.loadData();
                } else {
                    this.toast.error(res.message);
                }
            },
            error: () => { this.actionSaving.set(false); this.toast.error('Operation failed.'); }
        });
    }

    doSplit(): void {
        if (!this.selectedTable) return;
        this.tableSvc.split(this.selectedTable.id).subscribe({
            next: res => {
                if (res.success) {
                    this.toast.success('Table split.');
                    this.selectedTable = null;
                    this.loadData();
                } else this.toast.error(res.message);
            },
            error: () => this.toast.error('Split failed.')
        });
    }

    statusLabel(val: TableStatus): string {
        switch (val) {
            case 'AVAILABLE': return 'Available';
            case 'RESERVED':  return 'Reserved';
            case 'OCCUPIED':  return 'Occupied';
            case 'CLEANING':  return 'Cleaning';
            default:          return val;
        }
    }

    statusSeverity(val: TableStatus): 'success' | 'warn' | 'danger' | 'info' | 'secondary' {
        switch (val) {
            case 'AVAILABLE': return 'success';
            case 'RESERVED':  return 'info';
            case 'OCCUPIED':  return 'danger';
            case 'CLEANING':  return 'warn';
            default:          return 'secondary';
        }
    }
}
