// ============================================================
// permission-grid.component.ts
// Role dropdown + menu × permission checkbox matrix.
// Rows are grouped under collapsible category headers so the
// admin can see at a glance which permissions belong to which
// section (Dashboard, User Management, Administration, …).
// ============================================================
import { Component, inject, OnInit, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { SelectModule } from 'primeng/select';
import { ButtonModule } from 'primeng/button';
import { CheckboxModule } from 'primeng/checkbox';
import { SkeletonModule } from 'primeng/skeleton';
import { TooltipModule } from 'primeng/tooltip';
import { TagModule } from 'primeng/tag';
import { RolePermissionService } from '../services/role-permission.service';
import { RoleService } from '@/app/features/roles/services/role.service';
import { RoleDto } from '@/app/features/roles/models/role.models';
import {
    RolePermissionsGridDto,
    RoleMenuPermissionGridItemDto,
    MenuPermissionUpdateDto,
    SaveRolePermissionsDto
} from '../models/role-permission.models';
import { ToastService } from '@/app/core/services/toast.service';
import { AuthService } from '@/app/core/services/auth.service';

type PermFlag = 'canCreate' | 'canRead' | 'canUpdate' | 'canDelete' |
                'canApprove' | 'canExport' | 'canImport' | 'canAssign';

interface PermColumn { key: PermFlag; label: string; icon: string; color: string; }

const PERM_COLUMNS: PermColumn[] = [
    { key: 'canRead',    label: 'Read',    icon: 'pi pi-eye',          color: '#3b82f6' },
    { key: 'canCreate',  label: 'Create',  icon: 'pi pi-plus-circle',  color: '#22c55e' },
    { key: 'canUpdate',  label: 'Update',  icon: 'pi pi-pencil',       color: '#f59e0b' },
    { key: 'canDelete',  label: 'Delete',  icon: 'pi pi-trash',        color: '#ef4444' },
    { key: 'canApprove', label: 'Approve', icon: 'pi pi-check-circle', color: '#06b6d4' },
    { key: 'canExport',  label: 'Export',  icon: 'pi pi-upload',       color: '#8b5cf6' },
    { key: 'canImport',  label: 'Import',  icon: 'pi pi-download',     color: '#ec4899' },
    { key: 'canAssign',  label: 'Assign',  icon: 'pi pi-user-plus',    color: '#f97316' },
];

/** Category colour palette — cycles if more than 8 categories exist */
const CATEGORY_COLORS: string[] = [
    '#6366f1', '#0ea5e9', '#10b981', '#f59e0b',
    '#ef4444', '#8b5cf6', '#ec4899', '#14b8a6',
];

interface CategoryGroup {
    name: string;
    color: string;
    icon: string;
    rows: RoleMenuPermissionGridItemDto[];
    collapsed: boolean;
}

/** PrimeNG icon per well-known category name (falls back to pi-folder) */
function iconForCategory(name: string): string {
    const map: Record<string, string> = {
        'dashboard':       'pi pi-home',
        'user management': 'pi pi-users',
        'administration':  'pi pi-shield',
        'reports':         'pi pi-chart-bar',
        'analytics':       'pi pi-chart-line',
        'notifications':   'pi pi-bell',
        'ai tools':        'pi pi-sparkles',
    };
    return map[name.toLowerCase()] ?? 'pi pi-folder';
}

@Component({
    selector: 'app-permission-grid',
    standalone: true,
    imports: [
        CommonModule, FormsModule,
        SelectModule, ButtonModule, CheckboxModule, SkeletonModule, TooltipModule, TagModule
    ],
    template: `
    <div class="perm-wrapper">

        <!-- ── Compact single toolbar ── -->
        <div class="perm-toolbar">
            <!-- Left: icon + title -->
            <div class="toolbar-left">
                <span class="toolbar-icon"><i class="pi pi-shield"></i></span>
                <span class="toolbar-title">Role Permissions</span>
            </div>

            <!-- Center: role dropdown + stats -->
            <div class="toolbar-center">
                <p-select
                    [(ngModel)]="selectedRoleId"
                    [options]="roles()"
                    optionLabel="name"
                    optionValue="id"
                    placeholder="Select a role…"
                    [showClear]="true"
                    styleClass="toolbar-select"
                    (onChange)="onRoleChange($event.value)"
                >
                    <ng-template #selectedItem let-opt>
                        <div class="flex items-center gap-2">
                            <span class="role-dot">{{ opt.name.charAt(0) }}</span>
                            <span class="font-medium">{{ opt.name }}</span>
                        </div>
                    </ng-template>
                    <ng-template #item let-opt>
                        <div class="flex items-center gap-2 py-1">
                            <span class="role-dot">{{ opt.name.charAt(0) }}</span>
                            <div>
                                <div class="font-medium text-sm">{{ opt.name }}</div>
                                @if (opt.description) {
                                    <div class="text-xs text-muted-color">{{ opt.description }}</div>
                                }
                            </div>
                        </div>
                    </ng-template>
                </p-select>

                @if (gridData()) {
                    <p-tag
                        [value]="grantedCount() + ' / ' + totalCount()"
                        [severity]="grantedCount() === totalCount() ? 'success' : 'secondary'"
                        styleClass="text-xs shrink-0"
                    />
                }
            </div>

            <!-- Right: actions (only when UPDATE permission) -->
            @if (gridData()) {
                @if (canSave()) {
                    <div class="toolbar-right">
                        <p-button
                            icon="pi pi-check-square"
                            pTooltip="Grant All"
                            tooltipPosition="bottom"
                            severity="success"
                            [outlined]="true"
                            size="small"
                            (onClick)="grantAll()"
                        />
                        <p-button
                            icon="pi pi-times-circle"
                            pTooltip="Revoke All"
                            tooltipPosition="bottom"
                            severity="danger"
                            [outlined]="true"
                            size="small"
                            (onClick)="revokeAll()"
                        />
                        <p-button
                            label="Save"
                            icon="pi pi-save"
                            [loading]="saving()"
                            [disabled]="saving()"
                            size="small"
                            (onClick)="savePermissions()"
                        />
                    </div>
                } @else {
                    <div class="readonly-badge">
                        <i class="pi pi-lock"></i>
                        <span>Read-only</span>
                    </div>
                }
            }
        </div>

        <!-- ── Permission Table Card ── -->
        <div class="perm-table-card">

            <!-- Loading -->
            @if (loading()) {
                <div class="p-4 flex flex-col gap-2">
                    @for (_ of [1,2,3,4,5,6]; track $index) {
                        <p-skeleton height="2.5rem" borderRadius="6px" />
                    }
                </div>

            <!-- No role selected -->
            } @else if (!selectedRoleId) {
                <div class="perm-empty">
                    <i class="pi pi-arrow-up perm-empty-icon"></i>
                    <p>Select a role above to configure permissions</p>
                </div>

            <!-- No menus -->
            } @else if (!categoryGroups().length) {
                <div class="perm-empty">
                    <i class="pi pi-inbox perm-empty-icon"></i>
                    @if (!gridData()?.menuPermissions?.length) {
                        <p>No menus available for this role.</p>
                        <small style="opacity:.6">Add menus from Menu Management first.</small>
                    } @else {
                        <p>No accessible menus found.</p>
                        <small style="opacity:.6">You don't have access to any of this role's menus.</small>
                    }
                </div>

            <!-- Category-grouped matrix -->
            } @else {
                <div class="perm-scroll">
                    <table class="perm-matrix">
                        <thead>
                            <tr>
                                <th class="col-menu">
                                    <div class="menu-cell-head">
                                        <i class="pi pi-folder-open" style="font-size:0.8rem;opacity:0.6"></i>
                                        Menu / Module
                                    </div>
                                </th>

                                @for (col of permColumns; track col.key) {
                                    <th class="col-perm">
                                        <button
                                            class="col-toggle-btn"
                                            [class.col-active]="isColGranted(col.key)"
                                            [pTooltip]="canSave() ? (isColGranted(col.key) ? 'Revoke all ' : 'Grant all ') + col.label : col.label"
                                            tooltipPosition="top"
                                            [disabled]="!canSave()"
                                            (click)="toggleCol(col.key)"
                                        >
                                            <i [class]="col.icon" [style.color]="isColGranted(col.key) ? col.color : undefined"></i>
                                        </button>
                                        <span class="col-label">{{ col.label }}</span>
                                    </th>
                                }

                                <!-- Row-ALL column header -->
                                <th class="col-all">
                                    <button
                                        class="col-toggle-btn"
                                        [class.col-active]="isAllFullyGranted()"
                                        [pTooltip]="isAllFullyGranted() ? 'Revoke everything' : 'Grant everything'"
                                        tooltipPosition="top"
                                        [disabled]="!canSave()"
                                        (click)="isAllFullyGranted() ? revokeAll() : grantAll()"
                                    >
                                        <i class="pi pi-objects-column" [style.color]="isAllFullyGranted() ? '#6366f1' : undefined"></i>
                                    </button>
                                    <span class="col-label">All</span>
                                </th>
                            </tr>
                        </thead>

                        <tbody>
                            @for (group of categoryGroups(); track group.name) {

                                <!-- ── Category header row ── -->
                                <tr class="category-header-row" (click)="group.collapsed = !group.collapsed">
                                    <td [attr.colspan]="permColumns.length + 2" class="category-header-cell">
                                        <div class="category-header-inner">
                                            <!-- Colour swatch + icon -->
                                            <span class="cat-swatch" [style.background]="group.color">
                                                <i [class]="group.icon"></i>
                                            </span>
                                            <span class="cat-name">{{ group.name }}</span>
                                            <!-- Per-category granted/total badge -->
                                            <span class="cat-badge">
                                                {{ catGranted(group) }} / {{ catTotal(group) }}
                                            </span>
                                            <!-- Category-level toggle-all button -->
                                            @if (canSave()) {
                                                <button
                                                    class="cat-toggle-all-btn"
                                                    [pTooltip]="isCatFullyGranted(group) ? 'Revoke all in ' + group.name : 'Grant all in ' + group.name"
                                                    tooltipPosition="top"
                                                    (click)="toggleCategoryAll(group, $event)"
                                                >
                                                    <i [class]="isCatFullyGranted(group) ? 'pi pi-times-circle' : 'pi pi-check-square'"
                                                       [style.color]="isCatFullyGranted(group) ? '#ef4444' : '#22c55e'"></i>
                                                </button>
                                            }
                                            <!-- Collapse chevron -->
                                            <i class="cat-chevron pi"
                                               [class.pi-chevron-down]="!group.collapsed"
                                               [class.pi-chevron-right]="group.collapsed"
                                               [style.color]="group.color"></i>
                                        </div>
                                    </td>
                                </tr>

                                <!-- ── Menu rows for this category ── -->
                                @if (!group.collapsed) {
                                    @for (row of group.rows; track row.menuId) {
                                        <tr [class.row-full]="isAllGranted(row)">
                                            <td class="col-menu">
                                                <div class="menu-cell-body"
                                                     [class.menu-child]="(row.menuLevel ?? 1) > 1"
                                                     [style.border-left-color]="group.color">
                                                    <i class="pi pi-angle-right text-xs" style="opacity:0.4"></i>
                                                    {{ row.menuTitle }}
                                                </div>
                                            </td>

                                            @for (col of permColumns; track col.key) {
                                                <td class="col-perm">
                                                    <p-checkbox
                                                        [ngModel]="row[col.key]"
                                                        (ngModelChange)="onPermChange(row, col.key, $event)"
                                                        binary
                                                        [disabled]="!canSave()"
                                                        [inputId]="'cb-' + row.menuId + '-' + col.key"
                                                    />
                                                </td>
                                            }

                                            <td class="col-all">
                                                <p-checkbox
                                                    [ngModel]="isAllGranted(row)"
                                                    (ngModelChange)="toggleAll(row, $event)"
                                                    binary
                                                    [disabled]="!canSave()"
                                                    [inputId]="'cb-all-' + row.menuId"
                                                />
                                            </td>
                                        </tr>
                                    }
                                }
                            }
                        </tbody>
                    </table>
                </div>
            }
        </div>
    </div>
    `,
    styles: [`
        :host { display: block; }

        /* ── Toolbar ── */
        .perm-toolbar {
            display: flex;
            align-items: center;
            gap: 0.75rem;
            flex-wrap: wrap;
            background: var(--surface-card);
            border: 1px solid var(--surface-border);
            border-radius: 12px;
            padding: 0.625rem 1rem;
        }
        .toolbar-left {
            display: flex;
            align-items: center;
            gap: 0.5rem;
            flex-shrink: 0;
        }
        .toolbar-icon {
            width: 2rem;
            height: 2rem;
            border-radius: 8px;
            background: linear-gradient(135deg, var(--p-primary-color), color-mix(in srgb, var(--p-primary-color) 55%, #000));
            display: flex;
            align-items: center;
            justify-content: center;
            color: #fff;
            font-size: 0.875rem;
            flex-shrink: 0;
        }
        .toolbar-title {
            font-size: 1rem;
            font-weight: 700;
            color: var(--text-color);
            white-space: nowrap;
        }
        .toolbar-center {
            display: flex;
            align-items: center;
            gap: 0.5rem;
            flex: 1;
            min-width: 0;
        }
        :host ::ng-deep .toolbar-select {
            min-width: 240px;
            flex: 1;
        }
        .role-dot {
            width: 1.5rem;
            height: 1.5rem;
            border-radius: 50%;
            background: var(--p-primary-color);
            color: #fff;
            display: inline-flex;
            align-items: center;
            justify-content: center;
            font-weight: 700;
            font-size: 0.7rem;
            flex-shrink: 0;
            text-transform: uppercase;
        }
        .toolbar-right {
            display: flex;
            align-items: center;
            gap: 0.375rem;
            flex-shrink: 0;
        }

        /* ── Table card ── */
        .perm-table-card {
            background: var(--surface-card);
            border: 1px solid var(--surface-border);
            border-radius: 12px;
            overflow: hidden;
            min-height: 240px;
        }

        /* ── Empty ── */
        .perm-empty {
            display: flex;
            flex-direction: column;
            align-items: center;
            justify-content: center;
            gap: 0.625rem;
            padding: 3.5rem 2rem;
            color: var(--text-color-secondary);
            font-size: 0.875rem;
            text-align: center;
        }
        .perm-empty p { margin: 0; }
        .perm-empty-icon { font-size: 2.25rem; opacity: 0.25; }

        /* ── Scroll wrapper ── */
        .perm-scroll {
            overflow-x: auto;
            -webkit-overflow-scrolling: touch;
        }

        /* ── Matrix table ── */
        .perm-matrix {
            width: 100%;
            border-collapse: collapse;
            font-size: 0.8125rem;
            min-width: 660px;
        }
        .perm-matrix th,
        .perm-matrix td {
            padding: 0.4rem 0.5rem;
            border-bottom: 1px solid var(--surface-border);
            text-align: center;
            vertical-align: middle;
        }
        .perm-matrix th {
            background: var(--surface-ground);
            position: sticky;
            top: 0;
            z-index: 2;
        }
        .perm-matrix tbody tr { transition: background 0.1s; }
        .perm-matrix tbody tr:hover:not(.category-header-row) { background: var(--surface-hover); }
        .perm-matrix tbody tr.row-full {
            background: color-mix(in srgb, #22c55e 6%, transparent);
        }
        .perm-matrix tbody tr:last-child td { border-bottom: none; }

        /* ── Category header row ── */
        .category-header-row {
            cursor: pointer;
            user-select: none;
            background: var(--surface-ground) !important;
        }
        .category-header-row:hover {
            background: color-mix(in srgb, var(--surface-border) 50%, var(--surface-ground)) !important;
        }
        .category-header-cell {
            padding: 0 !important;
            border-bottom: 2px solid var(--surface-border) !important;
        }
        .category-header-inner {
            display: flex;
            align-items: center;
            gap: 0.5rem;
            padding: 0.45rem 0.875rem;
        }
        .cat-swatch {
            width: 1.5rem;
            height: 1.5rem;
            border-radius: 6px;
            display: inline-flex;
            align-items: center;
            justify-content: center;
            color: #fff;
            font-size: 0.7rem;
            flex-shrink: 0;
        }
        .cat-name {
            font-size: 0.75rem;
            font-weight: 700;
            letter-spacing: 0.04em;
            text-transform: uppercase;
            color: var(--text-color);
            flex: 1;
        }
        .cat-badge {
            font-size: 0.65rem;
            font-weight: 600;
            padding: 0.1rem 0.45rem;
            border-radius: 999px;
            background: var(--surface-border);
            color: var(--text-color-secondary);
        }
        .cat-toggle-all-btn {
            display: inline-flex;
            align-items: center;
            justify-content: center;
            width: 1.6rem;
            height: 1.6rem;
            border-radius: 6px;
            border: 1px solid transparent;
            background: transparent;
            cursor: pointer;
            transition: background 0.15s;
            font-size: 0.9rem;
        }
        .cat-toggle-all-btn:hover {
            background: var(--surface-hover);
            border-color: var(--surface-border);
        }
        .cat-chevron {
            font-size: 0.75rem;
            transition: transform 0.2s;
            flex-shrink: 0;
        }

        /* ── Column widths ── */
        .col-menu {
            text-align: left !important;
            min-width: 160px;
            width: 200px;
            padding-left: 0.875rem !important;
        }
        .col-perm { width: 68px; min-width: 60px; }
        .col-all  {
            width: 60px;
            min-width: 52px;
            background: color-mix(in srgb, #6366f1 6%, transparent) !important;
        }

        /* ── Column header content ── */
        .menu-cell-head {
            display: flex;
            align-items: center;
            gap: 0.375rem;
            font-weight: 600;
            font-size: 0.8rem;
            color: var(--text-color-secondary);
        }
        .col-label {
            display: block;
            font-size: 0.6rem;
            font-weight: 600;
            text-transform: uppercase;
            letter-spacing: 0.05em;
            color: var(--text-color-secondary);
            margin-top: 0.15rem;
        }

        /* ── Column toggle button ── */
        .col-toggle-btn {
            display: flex;
            flex-direction: column;
            align-items: center;
            justify-content: center;
            gap: 0;
            width: 2rem;
            height: 2rem;
            border-radius: 6px;
            border: 1px solid transparent;
            background: transparent;
            cursor: pointer;
            transition: background 0.15s, border-color 0.15s, transform 0.1s;
            margin: 0 auto;
            color: var(--text-color-secondary);
            font-size: 0.95rem;
        }
        .col-toggle-btn:hover:not(:disabled) {
            background: var(--surface-hover);
            border-color: var(--surface-border);
            transform: scale(1.1);
        }
        .col-toggle-btn.col-active {
            background: color-mix(in srgb, currentColor 8%, transparent);
            border-color: color-mix(in srgb, currentColor 25%, transparent);
        }
        .col-toggle-btn:disabled {
            opacity: 0.35;
            cursor: not-allowed;
        }

        /* ── Read-only badge ── */
        .readonly-badge {
            display: inline-flex;
            align-items: center;
            gap: 0.35rem;
            font-size: 0.72rem;
            font-weight: 600;
            color: var(--text-color-secondary);
            background: var(--surface-ground);
            border: 1px solid var(--surface-border);
            padding: 0.2rem 0.6rem;
            border-radius: 999px;
            flex-shrink: 0;
        }

        /* ── Row body ── */
        .menu-cell-body {
            display: flex;
            align-items: center;
            gap: 0.375rem;
            font-weight: 500;
            padding-left: 0.25rem;
            border-left: 3px solid transparent;
            border-radius: 2px;
        }
        .menu-cell-body.menu-child {
            padding-left: 1.25rem;
            font-weight: 400;
        }

        /* ── Responsive ── */
        @media (max-width: 700px) {
            .perm-toolbar { flex-direction: column; align-items: stretch; }
            .toolbar-center { flex-direction: column; align-items: stretch; }
            :host ::ng-deep .toolbar-select { min-width: unset; }
            .toolbar-right { justify-content: flex-end; }
        }
    `]
})
export class PermissionGridComponent implements OnInit {
    private permSvc = inject(RolePermissionService);
    private roleSvc = inject(RoleService);
    private toast   = inject(ToastService);
    private authSvc = inject(AuthService);

    roles          = signal<RoleDto[]>([]);
    gridData       = signal<RolePermissionsGridDto | null>(null);
    loading        = signal(false);
    saving         = signal(false);
    selectedRoleId: number | null = null;

    readonly permColumns = PERM_COLUMNS;

    // ── Security: write access + per-user menu scope ──────────────────────────

    /** True only when the logged-in user has UPDATE on /permissions */
    canSave = computed(() => this.authSvc.hasPermission('/permissions', 'UPDATE'));

    /** Set of menuIds the logged-in user personally has access to. */
    private userMenuIds = computed(() => {
        const user = this.authSvc.currentUser();
        if (!user) return new Set<number>();
        return new Set(user.menuPermissions.map(m => m.menuId));
    });

    /**
     * Only the rows from the role's permission grid whose menu the
     * logged-in user also has access to.
     */
    private visibleMenuPermissions = computed(() => {
        const all = this.gridData()?.menuPermissions ?? [];
        const ids = this.userMenuIds();
        if (ids.size === 0) return [];
        return all.filter(row => ids.has(row.menuId));
    });

    /**
     * Group the visible rows by categoryName, preserving the order they
     * arrive from the backend (already sorted by Category.DisplayOrder).
     * Rows with no category fall into an "Other" group at the end.
     */
    categoryGroups = computed<CategoryGroup[]>(() => {
        const rows = this.visibleMenuPermissions();
        const groupMap = new Map<string, CategoryGroup>();
        let colorIdx = 0;

        for (const row of rows) {
            const key = row.categoryName ?? 'Other';
            if (!groupMap.has(key)) {
                groupMap.set(key, {
                    name:      key,
                    color:     CATEGORY_COLORS[colorIdx++ % CATEGORY_COLORS.length],
                    icon:      iconForCategory(key),
                    rows:      [],
                    collapsed: false,
                });
            }
            groupMap.get(key)!.rows.push(row);
        }

        return Array.from(groupMap.values());
    });

    grantedCount = computed(() =>
        this.visibleMenuPermissions().reduce((sum, row) =>
            sum + this.permColumns.filter(c => row[c.key]).length, 0)
    );

    totalCount = computed(() =>
        this.visibleMenuPermissions().length * this.permColumns.length
    );

    // ── Category-level helpers ────────────────────────────────────────────────

    catGranted(group: CategoryGroup): number {
        return group.rows.reduce((sum, row) =>
            sum + this.permColumns.filter(c => row[c.key]).length, 0);
    }

    catTotal(group: CategoryGroup): number {
        return group.rows.length * this.permColumns.length;
    }

    isCatFullyGranted(group: CategoryGroup): boolean {
        return group.rows.length > 0 &&
               group.rows.every(row => this.permColumns.every(c => row[c.key]));
    }

    /** Toggle all permissions for every row inside a category. */
    toggleCategoryAll(group: CategoryGroup, event: Event): void {
        event.stopPropagation();   // don't collapse the group header
        const grant = !this.isCatFullyGranted(group);
        group.rows.forEach(row =>
            this.permColumns.forEach(c => { row[c.key] = grant; })
        );
    }

    ngOnInit(): void {
        this.roleSvc.getAll().subscribe(res => {
            if (res.success) this.roles.set(res.data);
        });
    }

    onRoleChange(roleId: number | null): void {
        this.gridData.set(null);
        if (!roleId) return;
        this.loading.set(true);
        this.permSvc.getGridByRole(roleId).subscribe({
            next: res => {
                if (res.success) this.gridData.set(res.data);
                else this.toast.error(res.message ?? 'Failed to load permissions.');
                this.loading.set(false);
            },
            error: () => {
                this.toast.error('Failed to load permissions.');
                this.loading.set(false);
            }
        });
    }

    // ── READ enforcement ──────────────────────────────────────────────────────

    onPermChange(row: RoleMenuPermissionGridItemDto, key: PermFlag, value: boolean): void {
        row[key] = value;
        if (key !== 'canRead' && value) {
            row.canRead = true;
        } else if (key === 'canRead' && !value) {
            this.permColumns.forEach(c => { if (c.key !== 'canRead') row[c.key] = false; });
        }
    }

    // ── Row helpers ───────────────────────────────────────────────────────────

    isAllGranted(row: RoleMenuPermissionGridItemDto): boolean {
        return this.permColumns.every(c => row[c.key]);
    }

    toggleAll(row: RoleMenuPermissionGridItemDto, value: boolean): void {
        this.permColumns.forEach(c => { row[c.key] = value; });
    }

    // ── Column helpers ────────────────────────────────────────────────────────

    isColGranted(key: PermFlag): boolean {
        const rows = this.visibleMenuPermissions();
        return rows.length > 0 && rows.every(row => row[key]);
    }

    toggleCol(key: PermFlag): void {
        const grant = !this.isColGranted(key);
        this.visibleMenuPermissions().forEach(row => {
            row[key] = grant;
            if (grant && key !== 'canRead') {
                row.canRead = true;
            } else if (!grant && key === 'canRead') {
                this.permColumns.forEach(c => { if (c.key !== 'canRead') row[c.key] = false; });
            }
        });
    }

    // ── Global helpers ────────────────────────────────────────────────────────

    isAllFullyGranted(): boolean {
        return this.grantedCount() === this.totalCount() && this.totalCount() > 0;
    }

    grantAll(): void {
        this.visibleMenuPermissions().forEach(row =>
            this.permColumns.forEach(c => { row[c.key] = true; })
        );
    }

    revokeAll(): void {
        this.visibleMenuPermissions().forEach(row =>
            this.permColumns.forEach(c => { row[c.key] = false; })
        );
    }

    // ── Save ──────────────────────────────────────────────────────────────────

    savePermissions(): void {
        if (!this.canSave()) return;
        const grid = this.gridData();
        if (!grid || !this.selectedRoleId) return;

        this.saving.set(true);
        const dto: SaveRolePermissionsDto = {
            roleId:    this.selectedRoleId,
            grantedBy: this.authSvc.currentUser()?.userId ?? 0,
            menuPermissions: grid.menuPermissions.map<MenuPermissionUpdateDto>(row => ({
                menuId:     row.menuId,
                canCreate:  row.canCreate,
                canRead:    row.canRead,
                canUpdate:  row.canUpdate,
                canDelete:  row.canDelete,
                canApprove: row.canApprove,
                canExport:  row.canExport,
                canImport:  row.canImport,
                canAssign:  row.canAssign
            }))
        };

        this.permSvc.savePermissions(dto).subscribe({
            next: res => {
                if (res.success) this.toast.success('Permissions saved successfully.');
                else this.toast.error(res.message);
                this.saving.set(false);
            },
            error: () => { this.toast.error('Save failed.'); this.saving.set(false); }
        });
    }
}
