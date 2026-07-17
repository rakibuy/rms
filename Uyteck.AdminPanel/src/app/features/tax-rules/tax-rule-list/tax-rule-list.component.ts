import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ConfirmationService } from 'primeng/api';
import { DialogModule } from 'primeng/dialog';
import { UyteckTable } from '@/app/shared/components/uyteck-table/uyteck-table';
import { ConfirmDialogComponent } from '@/app/shared/components/confirm-dialog/confirm-dialog.component';
import { UyteckColumn, UyteckTableConfig } from '@/app/shared/models/table.models';
import { TaxRuleService } from '../services/tax-rule.service';
import { TaxRuleDto } from '../models/tax-rule.models';
import { ToastService } from '@/app/core/services/toast.service';
import { TaxRuleFormComponent } from '../tax-rule-form/tax-rule-form.component';

@Component({
    selector: 'app-tax-rule-list',
    standalone: true,
    imports: [CommonModule, UyteckTable, ConfirmDialogComponent, DialogModule, TaxRuleFormComponent],
    providers: [ConfirmationService],
    template: `
        <div class="card p-4">
            <uyteck-table
                [columns]="columns"
                [data]="items()"
                [config]="tableConfig"
                [loading]="loading()"
                menuUrl="/tax-rules"
                (onAddClick)="openForm(null)"
                (onRowEdit)="openForm($event)"
                (onRowDelete)="confirmDelete($event)"
            />
        </div>

        <p-dialog
            [(visible)]="showForm"
            [header]="editingItem ? 'Edit Tax Rule' : 'Add New Tax Rule'"
            [modal]="true"
            [style]="{width: '480px'}"
            [draggable]="false"
            (onHide)="editingItem = null"
        >
            @if (showForm) {
                <app-tax-rule-form
                    [taxRule]="editingItem"
                    (saved)="onSaved()"
                    (cancelled)="showForm = false"
                />
            }
        </p-dialog>

        <app-confirm-dialog />
    `
})
export class TaxRuleListComponent implements OnInit {
    private taxRuleSvc = inject(TaxRuleService);
    private toast      = inject(ToastService);
    private confirmSvc = inject(ConfirmationService);

    items    = signal<TaxRuleDto[]>([]);
    loading  = signal(true);
    showForm = false;
    editingItem: TaxRuleDto | null = null;

    readonly columns: UyteckColumn[] = [
        { field: 'name',        header: 'Name',     sortable: true, minWidth: '160px' },
        { field: 'ruleType',    header: 'Type',     minWidth: '120px' },
        { field: 'ratePercent', header: 'Rate (%)', type: 'number', align: 'right', minWidth: '100px' },
        { field: 'branchName',  header: 'Branch',   minWidth: '140px', hideOnMobile: true, formatter: (val) => val ?? 'All Branches' },
        {
            field: 'isDefault', header: 'Default', type: 'badge', minWidth: '100px', align: 'center',
            formatter:     (val) => val ? 'Default' : '-',
            badgeSeverity: (val) => val ? 'info' : 'secondary'
        },
        {
            field: 'isActive', header: 'Status', type: 'badge', minWidth: '100px', align: 'center',
            formatter:     (val) => val ? 'Active' : 'Inactive',
            badgeSeverity: (val) => val ? 'success' : 'secondary'
        }
    ];

    tableConfig: UyteckTableConfig = {
        title:              'Tax Rules',
        lazy:               false,
        rows:               10,
        rowsPerPageOptions: [10, 25, 50],
        globalFilter:       true,
        globalFilterFields: ['name', 'ruleType'],
        addButton:          true,
        addButtonLabel:     'Add Tax Rule',
        showEditAction:     true,
        showDeleteAction:   true,
        striped:            true
    };

    ngOnInit(): void { this.loadData(); }

    private loadData(): void {
        this.loading.set(true);
        this.taxRuleSvc.getAll().subscribe({
            next: res => {
                if (res.success) this.items.set(res.data);
                this.loading.set(false);
            },
            error: () => this.loading.set(false)
        });
    }

    openForm(item: TaxRuleDto | null): void {
        this.editingItem = item;
        this.showForm     = true;
    }

    onSaved(): void {
        const wasEditing = !!this.editingItem;
        this.showForm    = false;
        this.editingItem = null;
        this.toast.success(wasEditing ? 'Tax rule updated successfully.' : 'Tax rule created successfully.');
        this.loadData();
    }

    confirmDelete(item: TaxRuleDto): void {
        this.confirmSvc.confirm({
            message:  `Are you sure you want to delete tax rule <strong>${item.name}</strong>?`,
            header:   'Confirm Delete',
            icon:     'pi pi-exclamation-triangle',
            acceptLabel: 'Delete',
            rejectLabel: 'Cancel',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => this.deleteItem(item.id)
        });
    }

    private deleteItem(id: number): void {
        this.taxRuleSvc.delete(id).subscribe({
            next: res => {
                if (res.success) { this.toast.success('Tax rule deleted.'); this.loadData(); }
                else this.toast.error(res.message);
            },
            error: () => this.toast.error('Delete failed.')
        });
    }
}
