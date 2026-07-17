import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { TableLazyLoadEvent } from 'primeng/table';
import { ConfirmationService } from 'primeng/api';
import { DialogModule } from 'primeng/dialog';
import { UyteckTable } from '@/app/shared/components/uyteck-table/uyteck-table';
import { ConfirmDialogComponent } from '@/app/shared/components/confirm-dialog/confirm-dialog.component';
import { UyteckColumn, UyteckTableConfig } from '@/app/shared/models/table.models';
import { IpRestrictionService } from '../services/ip-restriction.service';
import { IpRestrictionRuleDto, IpRestrictionRuleFilterDto } from '../models/ip-restriction.models';
import { ToastService } from '@/app/core/services/toast.service';
import { IpRestrictionFormComponent } from '../ip-restriction-form/ip-restriction-form.component';

@Component({
    selector: 'app-ip-restriction-list',
    standalone: true,
    imports: [
        CommonModule, RouterModule, UyteckTable,
        ConfirmDialogComponent, DialogModule, IpRestrictionFormComponent
    ],
    providers: [ConfirmationService],
    template: `
        <div class="card p-4">
            <div class="mb-4 rounded-border border border-surface-200 dark:border-surface-700 bg-surface-50 dark:bg-surface-950 p-3 text-sm text-surface-600 dark:text-surface-300">
                <i class="pi pi-info-circle text-primary mr-2"></i>
                Off by default: as long as no active rule exists, every request is allowed. Adding an
                <strong>allow</strong> rule switches the whole system into allow-list mode (only matching IPs pass).
                <strong>127.0.0.1 / ::1 / localhost</strong> can never be blocked, so this server can never lock itself out.
            </div>

            <uyteck-table
                [columns]="columns"
                [data]="rules()"
                [config]="tableConfig()"
                [loading]="loading()"
                menuUrl="/ip-restrictions"
                (onLazyLoad)="onLazyLoad($event)"
                (onAddClick)="openForm(null)"
                (onRowEdit)="openForm($event)"
                (onRowDelete)="confirmDelete($event)"
            />
        </div>

        <p-dialog
            [(visible)]="showForm"
            [header]="editingRule ? 'Edit IP Restriction Rule' : 'Add IP Restriction Rule'"
            [modal]="true"
            [style]="{width: '520px'}"
            [draggable]="false"
            (onHide)="editingRule = null"
        >
            @if (showForm) {
                <app-ip-restriction-form
                    [rule]="editingRule"
                    (saved)="onSaved()"
                    (cancelled)="showForm = false"
                />
            }
        </p-dialog>

        <app-confirm-dialog />
    `
})
export class IpRestrictionListComponent implements OnInit {
    private ruleSvc     = inject(IpRestrictionService);
    private toast       = inject(ToastService);
    private confirmSvc  = inject(ConfirmationService);

    rules   = signal<IpRestrictionRuleDto[]>([]);
    loading = signal(true);
    showForm = false;
    editingRule: IpRestrictionRuleDto | null = null;

    private currentFilter: IpRestrictionRuleFilterDto = {
        page: 1, pageSize: 10, sortField: 'createdAt', sortOrder: -1
    };

    readonly columns: UyteckColumn[] = [
        { field: 'ipAddressOrCidr', header: 'IP / CIDR', sortable: true, minWidth: '160px' },
        {
            field: 'isAllowed', header: 'Type', type: 'badge', minWidth: '100px', align: 'center',
            formatter:     (val) => val ? 'ALLOW' : 'BLOCK',
            badgeSeverity: (val) => val ? 'success' : 'danger'
        },
        { field: 'description', header: 'Description', minWidth: '200px', hideOnMobile: true },
        {
            field: 'isActive', header: 'Status', type: 'badge', minWidth: '100px', align: 'center',
            formatter:     (val) => val ? 'Active' : 'Inactive',
            badgeSeverity: (val) => val ? 'success' : 'danger'
        },
        { field: 'createdAt', header: 'Created', type: 'date', minWidth: '150px', hideOnMobile: true }
    ];

    tableConfig = signal<UyteckTableConfig>({
        title:              'IP Restriction Rules',
        lazy:               true,
        totalRecords:       0,
        rows:               10,
        rowsPerPageOptions: [10, 25, 50],
        sortField:          'createdAt',
        sortOrder:          -1,
        globalFilter:       true,
        globalFilterFields: ['ipAddressOrCidr', 'description'],
        addButton:          true,
        addButtonLabel:     'Add Rule',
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
            search:    (event.globalFilter as string) ?? undefined,
            sortField: (event.sortField as string) ?? 'createdAt',
            sortOrder: event.sortOrder ?? -1
        };
        this.loadData();
    }

    private loadData(): void {
        this.loading.set(true);
        this.ruleSvc.getPaged(this.currentFilter).subscribe({
            next: res => {
                if (res.success) {
                    this.rules.set(res.data.items);
                    this.tableConfig.update(c => ({ ...c, totalRecords: res.data.totalCount }));
                }
                this.loading.set(false);
            },
            error: () => this.loading.set(false)
        });
    }

    openForm(rule: IpRestrictionRuleDto | null): void {
        this.editingRule = rule;
        this.showForm    = true;
    }

    onSaved(): void {
        const wasEditing = !!this.editingRule;
        this.showForm     = false;
        this.editingRule  = null;
        this.toast.success(wasEditing ? 'Rule updated successfully.' : 'Rule created successfully.');
        this.loadData();
    }

    confirmDelete(rule: IpRestrictionRuleDto): void {
        this.confirmSvc.confirm({
            message:  `Are you sure you want to delete the rule for <strong>${rule.ipAddressOrCidr}</strong>?`,
            header:   'Confirm Delete',
            icon:     'pi pi-exclamation-triangle',
            acceptLabel: 'Delete',
            rejectLabel: 'Cancel',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => this.deleteRule(rule.id)
        });
    }

    private deleteRule(id: number): void {
        this.ruleSvc.delete(id).subscribe({
            next: res => {
                if (res.success) { this.toast.success('Rule deleted.'); this.loadData(); }
                else this.toast.error(res.message);
            },
            error: () => this.toast.error('Delete failed.')
        });
    }
}
