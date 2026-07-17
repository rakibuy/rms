import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ConfirmationService } from 'primeng/api';
import { DialogModule } from 'primeng/dialog';
import { UyteckTable } from '@/app/shared/components/uyteck-table/uyteck-table';
import { ConfirmDialogComponent } from '@/app/shared/components/confirm-dialog/confirm-dialog.component';
import { UyteckColumn, UyteckTableConfig } from '@/app/shared/models/table.models';
import { RoleService } from '../services/role.service';
import { RoleDto } from '../models/role.models';
import { ToastService } from '@/app/core/services/toast.service';
import { RoleFormComponent } from '../role-form/role-form.component';

@Component({
    selector: 'app-role-list',
    standalone: true,
    imports: [
        CommonModule, UyteckTable, ConfirmDialogComponent,
        DialogModule, RoleFormComponent
    ],
    providers: [ConfirmationService],
    template: `
        <div class="card p-4">
            <uyteck-table
                [columns]="columns"
                [data]="roles()"
                [config]="tableConfig"
                [loading]="loading()"
                menuUrl="/roles"
                (onAddClick)="openForm(null)"
                (onRowEdit)="openForm($event)"
                (onRowDelete)="confirmDelete($event)"
            />
        </div>

        <p-dialog
            [(visible)]="showForm"
            [header]="editingRole ? 'Edit Role' : 'Add New Role'"
            [modal]="true"
            [style]="{width:'480px'}"
            [draggable]="false"
            (onHide)="editingRole = null"
        >
            @if (showForm) {
                <app-role-form
                    [role]="editingRole"
                    [allRoles]="roles()"
                    (saved)="onSaved()"
                    (cancelled)="showForm = false"
                />
            }
        </p-dialog>

        <app-confirm-dialog />
    `
})
export class RoleListComponent implements OnInit {
    private roleSvc    = inject(RoleService);
    private toast      = inject(ToastService);
    private confirmSvc = inject(ConfirmationService);

    roles    = signal<RoleDto[]>([]);
    loading  = signal(true);
    showForm = false;
    editingRole: RoleDto | null = null;

    readonly columns: UyteckColumn[] = [
        { field: 'name',           header: 'Role Name',   sortable: true,  minWidth: '160px' },
        { field: 'description',    header: 'Description', sortable: false, minWidth: '200px' },
        { field: 'hierarchyLevel', header: 'Level',       sortable: true,  align: 'center', width: '80px' }
    ];

    readonly tableConfig: UyteckTableConfig = {
        title:              'Roles',
        lazy:               false,
        rows:               10,
        globalFilter:       true,
        globalFilterFields: ['name', 'description'],
        addButton:          true,
        addButtonLabel:     'Add Role',
        striped:            true
    };

    ngOnInit(): void { this.loadData(); }

    private loadData(): void {
        this.loading.set(true);
        this.roleSvc.getAll().subscribe({
            next: res => {
                if (res.success) this.roles.set(res.data);
                this.loading.set(false);
            },
            error: () => this.loading.set(false)
        });
    }

    openForm(role: RoleDto | null): void {
        this.editingRole = role;
        this.showForm    = true;
    }

    onSaved(): void {
        const wasEditing = !!this.editingRole;
        this.showForm    = false;
        this.editingRole = null;
        this.toast.success(wasEditing ? 'Role updated.' : 'Role created.');
        this.loadData();
    }

    confirmDelete(role: RoleDto): void {
        if (role.isSystem) {
            this.toast.error('System roles cannot be deleted.');
            return;
        }
        this.confirmSvc.confirm({
            message: `Delete role <strong>${role.name}</strong>?`,
            header:  'Confirm Delete',
            icon:    'pi pi-exclamation-triangle',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => {
                this.roleSvc.delete(role.id).subscribe({
                    next: res => {
                        if (res.success) { this.toast.success('Role deleted.'); this.loadData(); }
                        else this.toast.error(res.message);
                    },
                    error: () => this.toast.error('Delete failed.')
                });
            }
        });
    }
}
