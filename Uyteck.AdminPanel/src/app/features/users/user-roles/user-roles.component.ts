import { Component, inject, OnInit, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { TagModule } from 'primeng/tag';
import { DialogModule } from 'primeng/dialog';
import { MultiSelectModule } from 'primeng/multiselect';
import { InputTextModule } from 'primeng/inputtext';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { SkeletonModule } from 'primeng/skeleton';
import { TooltipModule } from 'primeng/tooltip';
import { UserService } from '../services/user.service';
import { RoleService } from '@/app/features/roles/services/role.service';
import { UserDto } from '../models/user.models';
import { RoleDto } from '@/app/features/roles/models/role.models';
import { ToastService } from '@/app/core/services/toast.service';

@Component({
    selector: 'app-user-roles',
    standalone: true,
    imports: [
        CommonModule, FormsModule, TableModule, ButtonModule,
        TagModule, DialogModule, MultiSelectModule, InputTextModule,
        IconFieldModule, InputIconModule, SkeletonModule, TooltipModule
    ],
    template: `
    <div class="card p-4">

        <!-- ── Toolbar ─────────────────────────────────────────────── -->
        <div class="ur-toolbar">
            <div class="ur-left">
                <span class="ur-icon"><i class="pi pi-shield"></i></span>
                <span class="ur-title">User Roles</span>
                <span class="ur-count">{{ allUsers().length }} users</span>
            </div>
            <div class="ur-right">
                <p-iconfield>
                    <p-inputicon class="pi pi-search" />
                    <input pInputText
                           [ngModel]="searchText()"
                           (ngModelChange)="searchText.set($event)"
                           placeholder="Search users..."
                           class="p-inputtext-sm"
                           style="width:220px" />
                </p-iconfield>
            </div>
        </div>

        <!-- ── Loading skeletons ───────────────────────────────────── -->
        @if (loading()) {
            <div class="flex flex-col gap-2 mt-2">
                @for (_ of [1,2,3,4,5,6]; track $index) {
                    <p-skeleton height="3rem" borderRadius="8px" />
                }
            </div>
        } @else {

        <!-- ── Table ──────────────────────────────────────────────── -->
        <p-table
            [value]="filteredUsers()"
            [rowHover]="true"
            styleClass="p-datatable-sm ur-table"
            [paginator]="filteredUsers().length > 10"
            [rows]="10"
            [rowsPerPageOptions]="[10, 25, 50]"
        >
            <ng-template #header>
                <tr>
                    <th style="min-width:200px">User</th>
                    <th style="min-width:180px">Email</th>
                    <th style="min-width:200px">Current Roles</th>
                    <th style="width:90px;text-align:center">Status</th>
                    <th style="width:120px;text-align:center">Action</th>
                </tr>
            </ng-template>

            <ng-template #body let-user>
                <tr>
                    <!-- User cell -->
                    <td>
                        <div class="user-cell">
                            <div class="avatar" [style.background]="avatarColor(user)">
                                {{ initials(user) }}
                            </div>
                            <div>
                                <div class="user-fullname">{{ user.firstName }} {{ user.lastName }}</div>
                                <div class="user-username">&#64;{{ user.username }}</div>
                            </div>
                        </div>
                    </td>

                    <!-- Email -->
                    <td class="email-cell">{{ user.email }}</td>

                    <!-- Roles chips -->
                    <td>
                        <div class="roles-cell">
                            @if (user.roles?.length) {
                                @for (role of user.roles; track role) {
                                    <span class="role-chip">{{ role }}</span>
                                }
                            } @else {
                                <span class="no-role">No roles assigned</span>
                            }
                        </div>
                    </td>

                    <!-- Status -->
                    <td style="text-align:center">
                        <p-tag [value]="user.isActive ? 'Active' : 'Inactive'"
                               [severity]="user.isActive ? 'success' : 'danger'"
                               styleClass="text-xs" />
                    </td>

                    <!-- Action -->
                    <td style="text-align:center">
                        <p-button
                            label="Assign"
                            icon="pi pi-user-edit"
                            size="small"
                            [outlined]="true"
                            severity="info"
                            pTooltip="Assign roles to this user"
                            tooltipPosition="left"
                            (onClick)="openAssign(user)"
                        />
                    </td>
                </tr>
            </ng-template>

            <ng-template #emptymessage>
                <tr>
                    <td colspan="5" class="empty-cell">
                        <i class="pi pi-inbox" style="font-size:2.5rem;opacity:.25;display:block;margin-bottom:.5rem"></i>
                        No users found.
                    </td>
                </tr>
            </ng-template>
        </p-table>
        }
    </div>

    <!-- ── Assign Roles Dialog ─────────────────────────────────── -->
    <p-dialog
        [(visible)]="showDialog"
        header="Assign Roles"
        [modal]="true"
        [style]="{width:'480px'}"
        [draggable]="false"
        [closable]="true"
        (onHide)="selectedUser = null"
    >
        @if (selectedUser && showDialog) {
            <!-- User info card -->
            <div class="assign-user-card">
                <div class="assign-avatar" [style.background]="avatarColor(selectedUser)">
                    {{ initials(selectedUser) }}
                </div>
                <div class="assign-user-info">
                    <div class="assign-user-name">
                        {{ selectedUser.firstName }} {{ selectedUser.lastName }}
                    </div>
                    <div class="assign-user-meta">&#64;{{ selectedUser.username }}</div>
                    <div class="assign-user-meta">{{ selectedUser.email }}</div>
                </div>
            </div>

            <div class="mt-4">
                <label class="block text-sm font-medium mb-2">Select Roles</label>
                <p-multiselect
                    [(ngModel)]="selectedRoleIds"
                    [options]="roles()"
                    optionLabel="name"
                    optionValue="id"
                    placeholder="Choose one or more roles"
                    styleClass="w-full"
                    [showClear]="true"
                />
                <small class="text-muted-color text-xs mt-1 block">
                    Existing roles will be replaced with the selected ones.
                </small>
            </div>

            <div class="flex justify-end gap-2 mt-4 pt-3 border-t border-surface-200 dark:border-surface-700">
                <p-button label="Cancel" severity="secondary" [outlined]="true"
                          (onClick)="showDialog = false" [disabled]="saving()" />
                <p-button label="Save Roles" icon="pi pi-check"
                          [loading]="saving()" (onClick)="saveRoles()" />
            </div>
        }
    </p-dialog>
    `,
    styles: [`
        :host { display: block; }

        /* ── Toolbar ─────────────────────────────── */
        .ur-toolbar {
            display: flex; align-items: center; justify-content: space-between;
            flex-wrap: wrap; gap: .75rem; margin-bottom: 1.25rem;
        }
        .ur-left  { display: flex; align-items: center; gap: .5rem; }
        .ur-right { display: flex; align-items: center; gap: .5rem; }
        .ur-icon {
            width: 2rem; height: 2rem; border-radius: 8px; flex-shrink: 0;
            background: linear-gradient(135deg, var(--p-primary-color), color-mix(in srgb, var(--p-primary-color) 55%, #000));
            display: flex; align-items: center; justify-content: center;
            color: #fff; font-size: .875rem;
        }
        .ur-title { font-size: 1rem; font-weight: 700; color: var(--text-color); }
        .ur-count {
            font-size: .75rem; padding: .2rem .55rem; border-radius: 999px;
            background: var(--surface-ground); color: var(--text-color-secondary);
        }

        /* ── Table ───────────────────────────────── */
        :host ::ng-deep .ur-table th {
            background: var(--surface-ground); font-size: .8rem;
            font-weight: 600; color: var(--text-color-secondary); padding: .5rem .75rem;
        }
        :host ::ng-deep .ur-table td {
            padding: .6rem .75rem; font-size: .8125rem;
            border-bottom: 1px solid var(--surface-border); vertical-align: middle;
        }
        :host ::ng-deep .ur-table tbody tr:hover td { background: var(--surface-hover); }

        /* ── User cell ───────────────────────────── */
        .user-cell { display: flex; align-items: center; gap: .6rem; }
        .avatar {
            width: 2.1rem; height: 2.1rem; border-radius: 50%; flex-shrink: 0;
            display: flex; align-items: center; justify-content: center;
            color: #fff; font-size: .72rem; font-weight: 700; letter-spacing: .02em;
        }
        .user-fullname { font-weight: 600; font-size: .8125rem; line-height: 1.25; }
        .user-username { font-size: .72rem; color: var(--text-color-secondary); }
        .email-cell { font-size: .78rem; color: var(--text-color-secondary); }

        /* ── Role chips ──────────────────────────── */
        .roles-cell { display: flex; flex-wrap: wrap; gap: .3rem; }
        .role-chip {
            display: inline-block; padding: .15rem .5rem; border-radius: 999px;
            font-size: .7rem; font-weight: 600;
            background: color-mix(in srgb, var(--p-primary-color) 12%, transparent);
            color: var(--p-primary-color); border: 1px solid color-mix(in srgb, var(--p-primary-color) 25%, transparent);
        }
        .no-role { font-size: .75rem; color: var(--text-color-secondary); font-style: italic; }
        .empty-cell { text-align: center; padding: 3rem 2rem; color: var(--text-color-secondary); }

        /* ── Assign dialog ───────────────────────── */
        .assign-user-card {
            display: flex; align-items: center; gap: 1rem;
            padding: .75rem 1rem; border-radius: 10px;
            background: var(--surface-ground); border: 1px solid var(--surface-border);
        }
        .assign-avatar {
            width: 3rem; height: 3rem; border-radius: 50%; flex-shrink: 0;
            display: flex; align-items: center; justify-content: center;
            color: #fff; font-size: 1rem; font-weight: 700;
        }
        .assign-user-name { font-weight: 700; font-size: .9375rem; }
        .assign-user-meta { font-size: .78rem; color: var(--text-color-secondary); line-height: 1.5; }
    `]
})
export class UserRolesComponent implements OnInit {
    private userSvc = inject(UserService);
    private roleSvc = inject(RoleService);
    private toast   = inject(ToastService);

    allUsers    = signal<UserDto[]>([]);
    roles       = signal<RoleDto[]>([]);
    loading     = signal(true);
    saving      = signal(false);
    searchText  = signal('');
    showDialog  = false;
    selectedUser: UserDto | null = null;
    selectedRoleIds: number[] = [];

    filteredUsers = computed(() => {
        const q = this.searchText().trim().toLowerCase();
        if (!q) return this.allUsers();
        return this.allUsers().filter(u =>
            u.username.toLowerCase().includes(q) ||
            u.email.toLowerCase().includes(q) ||
            u.firstName.toLowerCase().includes(q) ||
            u.lastName.toLowerCase().includes(q)
        );
    });

    ngOnInit(): void {
        this.loadUsers();
        this.roleSvc.getAll().subscribe(res => {
            if (res.success) this.roles.set(res.data);
        });
    }

    private loadUsers(): void {
        this.loading.set(true);
        this.userSvc.getAll(1, 500).subscribe({
            next: res => {
                if (res.success) this.allUsers.set(res.data.items);
                this.loading.set(false);
            },
            error: () => this.loading.set(false)
        });
    }

    openAssign(user: UserDto): void {
        this.selectedUser = user;
        const loaded = this.roles();
        this.selectedRoleIds = loaded
            .filter(r => user.roles?.includes(r.name))
            .map(r => r.id);
        this.showDialog = true;
    }

    saveRoles(): void {
        if (!this.selectedUser) return;
        this.saving.set(true);
        this.userSvc.assignRoles(this.selectedUser.id, this.selectedRoleIds).subscribe({
            next: res => {
                if (res.success) {
                    this.toast.success('Roles updated successfully.');
                    this.showDialog = false;
                    this.loadUsers();
                } else {
                    this.toast.error(res.message ?? 'Failed to update roles.');
                }
                this.saving.set(false);
            },
            error: () => { this.toast.error('Failed to update roles.'); this.saving.set(false); }
        });
    }

    initials(user: UserDto): string {
        const f = user.firstName?.[0] ?? '';
        const l = user.lastName?.[0] ?? '';
        return (f + l).toUpperCase() || user.username[0].toUpperCase();
    }

    avatarColor(user: UserDto): string {
        const colors = [
            '#6366f1','#8b5cf6','#ec4899','#f43f5e',
            '#f97316','#eab308','#22c55e','#14b8a6','#3b82f6','#06b6d4'
        ];
        let hash = 0;
        for (const ch of user.username) hash = ch.charCodeAt(0) + ((hash << 5) - hash);
        return colors[Math.abs(hash) % colors.length];
    }
}
