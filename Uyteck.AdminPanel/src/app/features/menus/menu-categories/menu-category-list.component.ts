import { Component, inject, OnInit, signal, computed } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { CommonModule } from '@angular/common';
import { ConfirmationService } from 'primeng/api';
import { ButtonModule } from 'primeng/button';
import { TagModule } from 'primeng/tag';
import { DialogModule } from 'primeng/dialog';
import { TooltipModule } from 'primeng/tooltip';
import { SkeletonModule } from 'primeng/skeleton';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { TableModule } from 'primeng/table';
import { InputTextModule } from 'primeng/inputtext';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { MenuCategoryService } from '../services/menu-category.service';
import { MenuCategoryDto } from '../models/menu.models';
import { ToastService } from '@/app/core/services/toast.service';
import { MenuCategoryFormComponent } from './menu-category-form.component';
import { AuthService } from '@/app/core/services/auth.service';

@Component({
    selector: 'app-menu-category-list',
    standalone: true,
    imports: [
        CommonModule, FormsModule,
        ButtonModule, TagModule, DialogModule,
        TooltipModule, SkeletonModule, ConfirmDialogModule,
        TableModule, InputTextModule, IconFieldModule, InputIconModule,
        MenuCategoryFormComponent
    ],
    providers: [ConfirmationService],
    template: `
    <div class="card p-4">

        <!-- ── Toolbar ─────────────────────────────────────────────── -->
        <div class="mcl-toolbar">
            <div class="mcl-toolbar-left">
                <span class="mcl-icon"><i class="pi pi-tag"></i></span>
                <span class="mcl-title">Menu Categories</span>
                <span class="mcl-count">{{ filteredCategories().length }} categories</span>
            </div>
            <div class="mcl-toolbar-right">
                <p-iconfield>
                    <p-inputicon class="pi pi-search" />
                    <input pInputText
                           [ngModel]="filterText()"
                           (ngModelChange)="filterText.set($event)"
                           placeholder="Search..."
                           class="p-inputtext-sm"
                           style="width:200px" />
                </p-iconfield>
                @if (canCreate()) {
                    <p-button label="Add Category" icon="pi pi-plus" size="small"
                              (onClick)="openForm(null)" />
                }
            </div>
        </div>

        <!-- ── Loading skeletons ────────────────────────────────────── -->
        @if (loading()) {
            <div class="flex flex-col gap-2 mt-3">
                @for (_ of [1,2,3,4,5]; track $index) {
                    <p-skeleton height="2.6rem" borderRadius="6px" />
                }
            </div>
        } @else {

        <!-- ── Table ──────────────────────────────────────────────── -->
        <p-table
            [value]="filteredCategories()"
            dataKey="id"
            [rowHover]="true"
            styleClass="p-datatable-sm mcl-table"
            [paginator]="categories().length > 10"
            [rows]="10"
            [rowsPerPageOptions]="[10, 25, 50]"
            [sortField]="'displayOrder'"
            [sortOrder]="1"
        >
            <ng-template #header>
                <tr>
                    <th pSortableColumn="name"         style="min-width:180px">Name <p-sortIcon field="name" /></th>
                    <th                                style="min-width:80px;text-align:center">Icon</th>
                    <th                                style="min-width:200px">Description</th>
                    <th pSortableColumn="displayOrder" style="width:80px;text-align:center">Order <p-sortIcon field="displayOrder" /></th>
                    <th pSortableColumn="menuCount"    style="width:80px;text-align:center">Menus <p-sortIcon field="menuCount" /></th>
                    <th                                style="width:80px;text-align:center">Active</th>
                    <th                                style="width:110px;text-align:center">Actions</th>
                </tr>
            </ng-template>

            <ng-template #body let-cat>
                <tr>
                    <!-- Name -->
                    <td>
                        <span class="cat-name">{{ cat.name }}</span>
                    </td>

                    <!-- Icon preview -->
                    <td style="text-align:center">
                        @if (cat.icon) {
                            <div class="icon-cell-wrap" [pTooltip]="cat.icon" tooltipPosition="top">
                                <i [class]="cat.icon" class="cat-icon-preview"></i>
                            </div>
                        } @else {
                            <span class="text-muted-color text-xs">—</span>
                        }
                    </td>

                    <!-- Description -->
                    <td class="desc-cell">{{ cat.description || '—' }}</td>

                    <!-- Display Order -->
                    <td style="text-align:center">{{ cat.displayOrder }}</td>

                    <!-- Menu Count -->
                    <td style="text-align:center">
                        <span class="menu-count-badge">{{ cat.menuCount }}</span>
                    </td>

                    <!-- Active -->
                    <td style="text-align:center">
                        <i [class]="cat.isActive ? 'pi pi-check-circle' : 'pi pi-times-circle'"
                           [style.color]="cat.isActive ? '#22c55e' : '#ef4444'"
                           [title]="cat.isActive ? 'Active' : 'Inactive'">
                        </i>
                    </td>

                    <!-- Actions -->
                    <td style="text-align:center">
                        @if (canUpdate()) {
                            <p-button icon="pi pi-pencil" [rounded]="true" [text]="true"
                                      severity="info" size="small"
                                      pTooltip="Edit" tooltipPosition="top"
                                      (onClick)="openForm(cat)" />
                        }
                        @if (canDelete()) {
                            <p-button icon="pi pi-trash" [rounded]="true" [text]="true"
                                      severity="danger" size="small"
                                      [pTooltip]="cat.menuCount > 0 ? 'Cannot delete — has ' + cat.menuCount + ' menus' : 'Delete'"
                                      tooltipPosition="top"
                                      [disabled]="cat.menuCount > 0"
                                      (onClick)="confirmDelete(cat)" />
                        }
                    </td>
                </tr>
            </ng-template>

            <ng-template #emptymessage>
                <tr>
                    <td colspan="7" class="empty-cell">
                        <i class="pi pi-inbox" style="font-size:2.5rem;opacity:.25;display:block;margin-bottom:.5rem"></i>
                        No menu categories found.
                    </td>
                </tr>
            </ng-template>
        </p-table>
        }
    </div>

    <!-- ── Add / Edit dialog ─────────────────────────────────────── -->
    <p-dialog
        [(visible)]="showForm"
        [header]="editingCategory ? 'Edit Category' : 'Add New Category'"
        [modal]="true"
        [style]="{width:'520px'}"
        [draggable]="false"
        [closable]="true"
        (onHide)="editingCategory = null"
    >
        @if (showForm) {
            <app-menu-category-form
                [category]="editingCategory"
                (saved)="onSaved()"
                (cancelled)="showForm = false"
            />
        }
    </p-dialog>

    <p-confirmDialog />
    `,
    styles: [`
        :host { display: block; }

        /* ── Toolbar ─────────────────────────────── */
        .mcl-toolbar {
            display: flex; align-items: center; justify-content: space-between;
            flex-wrap: wrap; gap: .75rem; margin-bottom: 1rem;
        }
        .mcl-toolbar-left  { display: flex; align-items: center; gap: .5rem; }
        .mcl-toolbar-right { display: flex; align-items: center; gap: .5rem; flex-wrap: wrap; }
        .mcl-icon {
            width: 2rem; height: 2rem; border-radius: 8px; flex-shrink: 0;
            background: linear-gradient(135deg, var(--p-primary-color), color-mix(in srgb, var(--p-primary-color) 55%, #000));
            display: flex; align-items: center; justify-content: center;
            color: #fff; font-size: .875rem;
        }
        .mcl-title { font-size: 1rem; font-weight: 700; color: var(--text-color); }
        .mcl-count {
            font-size: .75rem; padding: .2rem .55rem; border-radius: 999px;
            background: var(--surface-ground); color: var(--text-color-secondary);
        }

        /* ── Table ───────────────────────────────── */
        :host ::ng-deep .mcl-table th {
            background: var(--surface-ground); font-size: .8rem;
            font-weight: 600; color: var(--text-color-secondary);
            padding: .5rem .75rem; white-space: nowrap;
        }
        :host ::ng-deep .mcl-table td {
            padding: .45rem .75rem; font-size: .8125rem;
            border-bottom: 1px solid var(--surface-border); vertical-align: middle;
        }
        :host ::ng-deep .mcl-table tbody tr:hover td { background: var(--surface-hover); }

        /* ── Cells ───────────────────────────────── */
        .cat-name { font-weight: 600; color: var(--text-color); }
        .desc-cell { font-size: .78rem; color: var(--text-color-secondary); max-width: 200px; overflow: hidden; text-overflow: ellipsis; white-space: nowrap; }
        .icon-cell-wrap { display: inline-flex; align-items: center; justify-content: center; }
        .cat-icon-preview { font-size: 1.1rem; color: var(--p-primary-color); }
        .menu-count-badge {
            display: inline-flex; align-items: center; justify-content: center;
            min-width: 1.5rem; height: 1.5rem; border-radius: 999px;
            background: var(--surface-ground); color: var(--text-color-secondary);
            font-size: .72rem; font-weight: 700;
        }
        .empty-cell { text-align: center; padding: 3.5rem 2rem; color: var(--text-color-secondary); }
    `]
})
export class MenuCategoryListComponent implements OnInit {
    private categorySvc = inject(MenuCategoryService);
    private toast       = inject(ToastService);
    private authSvc     = inject(AuthService);

    canCreate = computed(() => this.authSvc.hasPermission('/menus/categories', 'CREATE'));
    canUpdate = computed(() => this.authSvc.hasPermission('/menus/categories', 'UPDATE'));
    canDelete = computed(() => this.authSvc.hasPermission('/menus/categories', 'DELETE'));
    private confirmSvc  = inject(ConfirmationService);

    categories      = signal<MenuCategoryDto[]>([]);
    loading         = signal(true);
    showForm        = false;
    filterText      = signal('');
    editingCategory: MenuCategoryDto | null = null;

    filteredCategories = computed(() => {
        const q = this.filterText().trim().toLowerCase();
        if (!q) return this.categories();
        return this.categories().filter(c =>
            c.name.toLowerCase().includes(q) ||
            (c.description?.toLowerCase() ?? '').includes(q) ||
            (c.icon?.toLowerCase() ?? '').includes(q)
        );
    });

    ngOnInit(): void { this.loadData(); }

    private loadData(): void {
        this.loading.set(true);
        this.categorySvc.getAll().subscribe({
            next: res => {
                if (res.success) this.categories.set(res.data);
                this.loading.set(false);
            },
            error: () => this.loading.set(false)
        });
    }

    openForm(cat: MenuCategoryDto | null): void {
        this.editingCategory = cat;
        this.showForm = true;
    }

    onSaved(): void {
        const wasEditing = !!this.editingCategory;
        this.showForm        = false;
        this.editingCategory = null;
        this.toast.success(wasEditing ? 'Category updated.' : 'Category created.');
        this.loadData();
    }

    confirmDelete(cat: MenuCategoryDto): void {
        this.confirmSvc.confirm({
            message: `Delete category "<strong>${cat.name}</strong>"?`,
            header:  'Confirm Delete',
            icon:    'pi pi-exclamation-triangle',
            acceptButtonProps: { severity: 'danger', label: 'Delete' },
            rejectButtonProps: { severity: 'secondary', outlined: true, label: 'Cancel' },
            accept: () => {
                this.categorySvc.delete(cat.id).subscribe({
                    next: res => {
                        if (res.success) { this.toast.success('Category deleted.'); this.loadData(); }
                        else this.toast.error(res.message);
                    },
                    error: () => this.toast.error('Delete failed.')
                });
            }
        });
    }
}
