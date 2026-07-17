import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { TableLazyLoadEvent } from 'primeng/table';
import { ConfirmationService } from 'primeng/api';
import { DialogModule } from 'primeng/dialog';
import { UyteckTable } from '@/app/shared/components/uyteck-table/uyteck-table';
import { ConfirmDialogComponent } from '@/app/shared/components/confirm-dialog/confirm-dialog.component';
import { UyteckColumn, UyteckTableConfig } from '@/app/shared/models/table.models';
import { UserService } from '../services/user.service';
import { UserDto, UserFilterDto } from '../models/user.models';
import { ToastService } from '@/app/core/services/toast.service';
import { UserFormComponent } from '../user-form/user-form.component';

@Component({
    selector: 'app-user-list',
    standalone: true,
    imports: [
        CommonModule, RouterModule, UyteckTable,
        ConfirmDialogComponent, DialogModule, UserFormComponent
    ],
    providers: [ConfirmationService],
    template: `
        <div class="card p-4">
            <uyteck-table
                [columns]="columns"
                [data]="users()"
                [config]="tableConfig()"
                [loading]="loading()"
                menuUrl="/users"
                (onLazyLoad)="onLazyLoad($event)"
                (onAddClick)="openForm(null)"
                (onRowEdit)="openForm($event)"
                (onRowDelete)="confirmDelete($event)"
            />
        </div>

        <p-dialog
            [(visible)]="showForm"
            [header]="editingUser ? 'Edit User' : 'Add New User'"
            [modal]="true"
            [style]="{width: '560px'}"
            [draggable]="false"
            (onHide)="editingUser = null"
        >
            @if (showForm) {
                <app-user-form
                    [user]="editingUser"
                    (saved)="onSaved()"
                    (cancelled)="showForm = false"
                />
            }
        </p-dialog>

        <app-confirm-dialog />
    `
})
export class UserListComponent implements OnInit {
    private userSvc    = inject(UserService);
    private toast      = inject(ToastService);
    private confirmSvc = inject(ConfirmationService);

    users    = signal<UserDto[]>([]);
    loading  = signal(true);
    showForm = false;
    editingUser: UserDto | null = null;

    private currentFilter: UserFilterDto = {
        page: 1, pageSize: 10, sortField: 'createdAt', sortOrder: -1
    };

    readonly columns: UyteckColumn[] = [
        { field: 'username',    header: 'Username',   sortable: true,  minWidth: '140px' },
        { field: 'email',       header: 'Email',       sortable: true,  minWidth: '180px', hideOnMobile: true },
        { field: 'firstName',   header: 'First Name',  sortable: true,  minWidth: '120px' },
        { field: 'lastName',    header: 'Last Name',   sortable: true,  minWidth: '120px', hideOnMobile: true },
        {
            field: 'isActive', header: 'Status', type: 'badge', minWidth: '100px', align: 'center',
            formatter:    (val) => val ? 'Active' : 'Inactive',
            badgeSeverity: (val) => val ? 'success' : 'danger'
        },
        { field: 'createdAt',   header: 'Created',    type: 'date', sortable: true, minWidth: '120px', hideOnMobile: true },
        { field: 'lastLoginAt', header: 'Last Login', type: 'date', minWidth: '120px', hideOnMobile: true }
    ];

    tableConfig = signal<UyteckTableConfig>({
        title:              'Users',
        lazy:               true,
        totalRecords:       0,
        rows:               10,
        rowsPerPageOptions: [10, 25, 50],
        sortField:          'createdAt',
        sortOrder:          -1,
        globalFilter:       false,
        addButton:          true,
        addButtonLabel:     'Add User',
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
        this.userSvc.getPaged(this.currentFilter).subscribe({
            next: res => {
                if (res.success) {
                    this.users.set(res.data.items);
                    this.tableConfig.update(c => ({ ...c, totalRecords: res.data.totalCount }));
                }
                this.loading.set(false);
            },
            error: () => this.loading.set(false)
        });
    }

    openForm(user: UserDto | null): void {
        this.editingUser = user;
        this.showForm    = true;
    }

    onSaved(): void {
        const wasEditing = !!this.editingUser;
        this.showForm    = false;
        this.editingUser = null;
        this.toast.success(wasEditing ? 'User updated successfully.' : 'User created successfully.');
        this.loadData();
    }

    confirmDelete(user: UserDto): void {
        if (user.isSystem) {
            this.toast.error('System users cannot be deleted.');
            return;
        }
        this.confirmSvc.confirm({
            message:  `Are you sure you want to delete user <strong>${user.username}</strong>?`,
            header:   'Confirm Delete',
            icon:     'pi pi-exclamation-triangle',
            acceptLabel: 'Delete',
            rejectLabel: 'Cancel',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => this.deleteUser(user.id)
        });
    }

    private deleteUser(id: number): void {
        this.userSvc.delete(id).subscribe({
            next: res => {
                if (res.success) { this.toast.success('User deleted.'); this.loadData(); }
                else this.toast.error(res.message);
            },
            error: () => this.toast.error('Delete failed.')
        });
    }
}
