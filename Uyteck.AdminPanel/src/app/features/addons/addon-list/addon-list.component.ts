import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { TableLazyLoadEvent } from 'primeng/table';
import { ConfirmationService } from 'primeng/api';
import { DialogModule } from 'primeng/dialog';
import { UyteckTable } from '@/app/shared/components/uyteck-table/uyteck-table';
import { ConfirmDialogComponent } from '@/app/shared/components/confirm-dialog/confirm-dialog.component';
import { UyteckColumn, UyteckTableConfig } from '@/app/shared/models/table.models';
import { AddonService } from '../services/addon.service';
import { AddonDto, AddonFilterDto } from '../models/addon.models';
import { ToastService } from '@/app/core/services/toast.service';
import { AddonFormComponent } from '../addon-form/addon-form.component';

@Component({
    selector: 'app-addon-list',
    standalone: true,
    imports: [
        CommonModule, RouterModule, UyteckTable,
        ConfirmDialogComponent, DialogModule, AddonFormComponent
    ],
    providers: [ConfirmationService],
    template: `
        <div class="card p-4">
            <uyteck-table
                [columns]="columns"
                [data]="addons()"
                [config]="tableConfig()"
                [loading]="loading()"
                menuUrl="/addons"
                (onLazyLoad)="onLazyLoad($event)"
                (onAddClick)="openForm(null)"
                (onRowEdit)="openForm($event)"
                (onRowDelete)="confirmDelete($event)"
            />
        </div>

        <p-dialog
            [(visible)]="showForm"
            [header]="editingAddon ? 'Edit Add-on' : 'Add New Add-on'"
            [modal]="true"
            [style]="{width: '460px'}"
            [draggable]="false"
            (onHide)="editingAddon = null"
        >
            @if (showForm) {
                <app-addon-form
                    [addon]="editingAddon"
                    (saved)="onSaved()"
                    (cancelled)="showForm = false"
                />
            }
        </p-dialog>

        <app-confirm-dialog />
    `
})
export class AddonListComponent implements OnInit {
    private addonSvc   = inject(AddonService);
    private toast      = inject(ToastService);
    private confirmSvc = inject(ConfirmationService);

    addons  = signal<AddonDto[]>([]);
    loading = signal(true);
    showForm = false;
    editingAddon: AddonDto | null = null;

    private currentFilter: AddonFilterDto = {
        page: 1, pageSize: 10, sortField: 'name', sortOrder: 1
    };

    readonly columns: UyteckColumn[] = [
        { field: 'name',       header: 'Name',        sortable: true,  minWidth: '160px' },
        { field: 'extraPrice', header: 'Extra Price',  sortable: true, type: 'currency', currencyCode: 'BDT', align: 'right' },
        {
            field: 'isActive', header: 'Status', type: 'badge', minWidth: '100px', align: 'center',
            formatter:    (val) => val ? 'Active' : 'Inactive',
            badgeSeverity: (val) => val ? 'success' : 'danger'
        }
    ];

    tableConfig = signal<UyteckTableConfig>({
        title:              'Add-ons',
        lazy:               true,
        totalRecords:       0,
        rows:               10,
        rowsPerPageOptions: [10, 25, 50],
        sortField:          'name',
        sortOrder:          1,
        globalFilter:       false,
        addButton:          true,
        addButtonLabel:     'Add Add-on',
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
        this.addonSvc.getPaged(this.currentFilter).subscribe({
            next: res => {
                if (res.success) {
                    this.addons.set(res.data.items);
                    this.tableConfig.update(c => ({ ...c, totalRecords: res.data.totalCount }));
                }
                this.loading.set(false);
            },
            error: () => this.loading.set(false)
        });
    }

    openForm(addon: AddonDto | null): void {
        this.editingAddon = addon;
        this.showForm     = true;
    }

    onSaved(): void {
        const wasEditing = !!this.editingAddon;
        this.showForm     = false;
        this.editingAddon = null;
        this.toast.success(wasEditing ? 'Add-on updated successfully.' : 'Add-on created successfully.');
        this.loadData();
    }

    confirmDelete(addon: AddonDto): void {
        this.confirmSvc.confirm({
            message:  `Are you sure you want to delete add-on <strong>${addon.name}</strong>?`,
            header:   'Confirm Delete',
            icon:     'pi pi-exclamation-triangle',
            acceptLabel: 'Delete',
            rejectLabel: 'Cancel',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => this.deleteAddon(addon.id)
        });
    }

    private deleteAddon(id: number): void {
        this.addonSvc.delete(id).subscribe({
            next: res => {
                if (res.success) { this.toast.success('Add-on deleted.'); this.loadData(); }
                else this.toast.error(res.message);
            },
            error: () => this.toast.error('Delete failed.')
        });
    }
}
