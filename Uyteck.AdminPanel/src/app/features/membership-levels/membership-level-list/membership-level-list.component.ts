import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ConfirmationService } from 'primeng/api';
import { DialogModule } from 'primeng/dialog';
import { UyteckTable } from '@/app/shared/components/uyteck-table/uyteck-table';
import { ConfirmDialogComponent } from '@/app/shared/components/confirm-dialog/confirm-dialog.component';
import { UyteckColumn, UyteckTableConfig } from '@/app/shared/models/table.models';
import { MembershipLevelService } from '../services/membership-level.service';
import { MembershipLevelDto } from '../models/membership-level.models';
import { ToastService } from '@/app/core/services/toast.service';
import { MembershipLevelFormComponent } from '../membership-level-form/membership-level-form.component';

@Component({
    selector: 'app-membership-level-list',
    standalone: true,
    imports: [CommonModule, UyteckTable, ConfirmDialogComponent, DialogModule, MembershipLevelFormComponent],
    providers: [ConfirmationService],
    template: `
        <div class="card p-4">
            <uyteck-table
                [columns]="columns"
                [data]="levels()"
                [config]="tableConfig"
                [loading]="loading()"
                menuUrl="/membership-levels"
                (onAddClick)="openForm(null)"
                (onRowEdit)="openForm($event)"
                (onRowDelete)="confirmDelete($event)"
            />
        </div>

        <p-dialog
            [(visible)]="showForm"
            [header]="editingLevel ? 'Edit Membership Level' : 'Add Membership Level'"
            [modal]="true"
            [style]="{width:'480px'}"
            [draggable]="false"
            (onHide)="editingLevel = null"
        >
            @if (showForm) {
                <app-membership-level-form
                    [level]="editingLevel"
                    (saved)="onSaved()"
                    (cancelled)="showForm = false"
                />
            }
        </p-dialog>

        <app-confirm-dialog />
    `
})
export class MembershipLevelListComponent implements OnInit {
    private levelSvc   = inject(MembershipLevelService);
    private toast      = inject(ToastService);
    private confirmSvc = inject(ConfirmationService);

    levels   = signal<MembershipLevelDto[]>([]);
    loading  = signal(true);
    showForm = false;
    editingLevel: MembershipLevelDto | null = null;

    readonly columns: UyteckColumn[] = [
        { field: 'displayOrder',       header: 'Order',       sortable: true, align: 'center', width: '80px' },
        { field: 'name',               header: 'Name',        sortable: true, minWidth: '140px' },
        { field: 'minPointsRequired',  header: 'Min Points',  sortable: true, type: 'number', align: 'right' },
        { field: 'discountPercent',    header: 'Discount %',  sortable: true, type: 'number', align: 'right' },
        {
            field: 'isActive', header: 'Status', type: 'badge', minWidth: '100px', align: 'center',
            formatter:     (val) => val ? 'Active' : 'Inactive',
            badgeSeverity: (val) => val ? 'success' : 'danger'
        }
    ];

    readonly tableConfig: UyteckTableConfig = {
        title:              'Membership Levels',
        lazy:               false,
        rows:               10,
        globalFilter:       true,
        globalFilterFields: ['name'],
        addButton:          true,
        addButtonLabel:     'Add Membership Level',
        striped:            true
    };

    ngOnInit(): void { this.loadData(); }

    private loadData(): void {
        this.loading.set(true);
        this.levelSvc.getAll().subscribe({
            next: res => {
                if (res.success) this.levels.set(res.data);
                this.loading.set(false);
            },
            error: () => this.loading.set(false)
        });
    }

    openForm(level: MembershipLevelDto | null): void {
        this.editingLevel = level;
        this.showForm     = true;
    }

    onSaved(): void {
        const wasEditing = !!this.editingLevel;
        this.showForm     = false;
        this.editingLevel = null;
        this.toast.success(wasEditing ? 'Membership level updated.' : 'Membership level created.');
        this.loadData();
    }

    confirmDelete(level: MembershipLevelDto): void {
        this.confirmSvc.confirm({
            message: `Delete membership level <strong>${level.name}</strong>?`,
            header:  'Confirm Delete',
            icon:    'pi pi-exclamation-triangle',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => {
                this.levelSvc.delete(level.id).subscribe({
                    next: res => {
                        if (res.success) { this.toast.success('Membership level deleted.'); this.loadData(); }
                        else this.toast.error(res.message);
                    },
                    error: () => this.toast.error('Delete failed.')
                });
            }
        });
    }
}
