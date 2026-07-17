import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ConfirmationService, TreeNode } from 'primeng/api';
import { TreeTableModule } from 'primeng/treetable';
import { ButtonModule } from 'primeng/button';
import { TagModule } from 'primeng/tag';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { TooltipModule } from 'primeng/tooltip';
import { SkeletonModule } from 'primeng/skeleton';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { MenuService } from '../services/menu.service';
import { MenuDto } from '../models/menu.models';
import { ToastService } from '@/app/core/services/toast.service';
import { MenuFormComponent } from '../menu-form/menu-form.component';
import { AuthService } from '@/app/core/services/auth.service';

@Component({
    selector: 'app-menu-list',
    standalone: true,
    imports: [
        CommonModule, FormsModule, TreeTableModule, ButtonModule,
        TagModule, DialogModule, InputTextModule,
        IconFieldModule, InputIconModule,
        TooltipModule, SkeletonModule, ConfirmDialogModule, MenuFormComponent
    ],
    providers: [ConfirmationService],
    template: `
    <div class="card p-4">

        <div class="ml-toolbar">
            <div class="ml-toolbar-left">
                <span class="ml-icon"><i class="pi pi-bars"></i></span>
                <span class="ml-title">Menu Management</span>
                <span class="ml-count">{{ flatMenus().length }} menus</span>
            </div>
            <div class="ml-toolbar-right">
                <p-iconfield>
                    <p-inputicon class="pi pi-search" />
                    <input pInputText [(ngModel)]="filterText" placeholder="Search..."
                           class="p-inputtext-sm" style="width:200px" />
                </p-iconfield>
                @if (canCreate()) {
                    <p-button label="Add Menu" icon="pi pi-plus" size="small"
                              (onClick)="openForm(null)" />
                }
            </div>
        </div>

        @if (loading()) {
            <div class="flex flex-col gap-2 mt-3">
                @for (_ of [1,2,3,4,5,6]; track $index) {
                    <p-skeleton height="2.4rem" borderRadius="6px" />
                }
            </div>
        } @else {
            <p-treetable
                [value]="treeNodes()"
                [globalFilterFields]="['title','url','menuType','icon','categoryName']"
                [filterDelay]="300"
                dataKey="id"
                [rowHover]="true"
                styleClass="p-treetable-sm menu-tree"
                (onNodeExpand)="onNodeToggle()"
                (onNodeCollapse)="onNodeToggle()"
            >
                <ng-template #caption>
                    <div style="display:none">{{ filterText }}</div>
                </ng-template>

                <ng-template #header>
                    <tr>
                        <th style="min-width:220px">Title</th>
                        <th style="width:90px;text-align:center">Type</th>
                        <th style="min-width:120px">Category</th>
                        <th style="min-width:160px">URL / Path</th>
                        <th style="min-width:140px">Icon</th>
                        <th style="width:60px;text-align:center">Order</th>
                        <th style="width:60px;text-align:center">Active</th>
                        <th style="width:100px;text-align:center">Actions</th>
                    </tr>
                </ng-template>

                <ng-template #body let-rowNode let-rowData="rowData">
                    <tr [ttRow]="rowNode"
                        [class.parent-row]="rowData.menuType === 'PARENT'"
                        [class.child-row]="rowData.menuType !== 'PARENT'">

                        <td>
                            <p-treeTableToggler [rowNode]="rowNode" />
                            <i [class]="rowData.icon || 'pi pi-circle'" class="menu-row-icon"
                               [style.opacity]="rowData.menuType === 'PARENT' ? '1' : '0.65'">
                            </i>
                            @if (rowData.menuType === 'PARENT') {
                                <strong>{{ rowData.title }}</strong>
                            } @else {
                                {{ rowData.title }}
                            }
                        </td>

                        <td style="text-align:center">
                            <p-tag [value]="rowData.menuType"
                                   [severity]="rowData.menuType === 'PARENT' ? 'info'
                                             : rowData.menuType === 'CHILD'  ? 'success' : 'warn'"
                                   styleClass="text-xs" />
                        </td>

                        <td>
                            @if (rowData.categoryName) {
                                <span class="category-badge">
                                    <i class="pi pi-tag" style="font-size:.7rem"></i>
                                    {{ rowData.categoryName }}
                                </span>
                            } @else {
                                <span class="text-muted-color text-xs">-</span>
                            }
                        </td>

                        <td class="url-cell">{{ rowData.url || '-' }}</td>

                        <td class="icon-cell">
                            @if (rowData.icon) {
                                <i [class]="rowData.icon" class="icon-preview"></i>
                                <code>{{ rowData.icon }}</code>
                            } @else {
                                <span class="text-muted-color">-</span>
                            }
                        </td>

                        <td style="text-align:center">{{ rowData.displayOrder }}</td>

                        <td style="text-align:center">
                            <i [class]="rowData.isActive ? 'pi pi-check-circle' : 'pi pi-times-circle'"
                               [style.color]="rowData.isActive ? '#22c55e' : '#ef4444'">
                            </i>
                        </td>

                        <td style="text-align:center">
                            @if (canUpdate()) {
                                <p-button icon="pi pi-pencil" [rounded]="true" [text]="true"
                                          severity="info" size="small"
                                          pTooltip="Edit" tooltipPosition="top"
                                          (onClick)="openForm(rowData)" />
                            }
                            @if (canDelete()) {
                                <p-button icon="pi pi-trash" [rounded]="true" [text]="true"
                                          severity="danger" size="small"
                                          [disabled]="rowData.isSystem"
                                          [pTooltip]="rowData.isSystem ? 'System menu — cannot be deleted' : 'Delete'"
                                          tooltipPosition="top"
                                          (onClick)="confirmDelete(rowData)" />
                            }
                        </td>
                    </tr>
                </ng-template>

                <ng-template #emptymessage>
                    <tr>
                        <td colspan="8" class="empty-cell">
                            <i class="pi pi-inbox" style="font-size:2.5rem;opacity:.25;display:block;margin-bottom:.5rem"></i>
                            No menus found.
                        </td>
                    </tr>
                </ng-template>
            </p-treetable>
        }
    </div>

    <p-dialog [(visible)]="showForm"
              [header]="editingMenu ? 'Edit Menu' : 'Add New Menu'"
              [modal]="true" [style]="{width:'580px'}"
              [draggable]="false" [closable]="true"
              (onHide)="editingMenu = null">
        @if (showForm) {
            <app-menu-form
                [menu]="editingMenu"
                [allMenus]="flatMenus()"
                (saved)="onSaved()"
                (cancelled)="showForm = false"
            />
        }
    </p-dialog>

    <p-confirmDialog />
    `,
    styles: [`
        :host { display: block; }

        .ml-toolbar {
            display: flex; align-items: center; justify-content: space-between;
            flex-wrap: wrap; gap: .75rem; margin-bottom: 1rem;
        }
        .ml-toolbar-left  { display: flex; align-items: center; gap: .5rem; }
        .ml-toolbar-right { display: flex; align-items: center; gap: .5rem; flex-wrap: wrap; }
        .ml-icon {
            width: 2rem; height: 2rem; border-radius: 8px; flex-shrink: 0;
            background: linear-gradient(135deg, var(--p-primary-color), color-mix(in srgb, var(--p-primary-color) 55%, #000));
            display: flex; align-items: center; justify-content: center;
            color: #fff; font-size: .875rem;
        }
        .ml-title { font-size: 1rem; font-weight: 700; color: var(--text-color); }
        .ml-count {
            font-size: .75rem; padding: .2rem .55rem; border-radius: 999px;
            background: var(--surface-ground); color: var(--text-color-secondary);
        }

        :host ::ng-deep .menu-tree .p-treetable-header { display: none; }
        :host ::ng-deep .menu-tree .p-treetable-toggler {
            width: 1.4rem; height: 1.4rem; margin-right: .25rem;
        }
        :host ::ng-deep .menu-tree th {
            background: var(--surface-ground); font-size: .8rem;
            font-weight: 600; color: var(--text-color-secondary);
            padding: .5rem .75rem; white-space: nowrap;
        }
        :host ::ng-deep .menu-tree td {
            padding: .4rem .75rem; font-size: .8125rem;
            border-bottom: 1px solid var(--surface-border); vertical-align: middle;
        }
        :host ::ng-deep .parent-row > td {
            background: color-mix(in srgb, var(--p-primary-color) 5%, transparent);
            font-weight: 600;
        }
        :host ::ng-deep .child-row:hover > td { background: var(--surface-hover); }

        .menu-row-icon { margin-right: .375rem; font-size: .85rem; }
        .url-cell { font-size: .78rem; color: var(--text-color-secondary); font-family: monospace; }
        .icon-cell { display: flex; align-items: center; gap: .375rem; }
        .icon-preview { font-size: .95rem; }
        code { font-size: .72rem; color: var(--text-color-secondary); background: var(--surface-ground); padding: .1rem .3rem; border-radius: 4px; }
        .empty-cell { text-align: center; padding: 3.5rem 2rem; color: var(--text-color-secondary); }

        .category-badge {
            display: inline-flex; align-items: center; gap: .3rem;
            font-size: .72rem; padding: .15rem .5rem; border-radius: 999px;
            background: color-mix(in srgb, var(--p-primary-color) 10%, transparent);
            color: var(--p-primary-color); font-weight: 500;
        }
    `]
})
export class MenuListComponent implements OnInit {
    private menuSvc    = inject(MenuService);
    private toast      = inject(ToastService);
    private confirmSvc = inject(ConfirmationService);
    private authSvc    = inject(AuthService);

    canCreate = computed(() => this.authSvc.hasPermission('/menus', 'CREATE'));
    canUpdate = computed(() => this.authSvc.hasPermission('/menus', 'UPDATE'));
    canDelete = computed(() => this.authSvc.hasPermission('/menus', 'DELETE'));

    flatMenus  = signal<MenuDto[]>([]);
    treeNodes  = signal<TreeNode[]>([]);
    loading    = signal(true);
    showForm   = false;
    filterText = '';
    editingMenu: MenuDto | null = null;

    ngOnInit(): void { this.loadData(); }

    private loadData(): void {
        this.loading.set(true);
        this.menuSvc.getAll().subscribe({
            next: res => {
                if (res.success) {
                    this.flatMenus.set(res.data);
                    this.treeNodes.set(this.buildTree(res.data));
                }
                this.loading.set(false);
            },
            error: () => this.loading.set(false)
        });
    }

    private buildTree(menus: MenuDto[]): TreeNode[] {
        const tops = menus
            .filter(m => m.menuType === 'PARENT' || !m.parentMenuId)
            .sort((a, b) => a.displayOrder - b.displayOrder);

        const childMap = new Map<number, MenuDto[]>();
        menus
            .filter(m => m.parentMenuId != null && m.menuType !== 'PARENT')
            .forEach(m => {
                if (!childMap.has(m.parentMenuId!)) childMap.set(m.parentMenuId!, []);
                childMap.get(m.parentMenuId!)!.push(m);
            });

        return tops.map(p => ({
            data:     p,
            expanded: true,
            children: (childMap.get(p.id) ?? [])
                .sort((a, b) => a.displayOrder - b.displayOrder)
                .map(c => ({ data: c }))
        }));
    }

    onNodeToggle(): void {}

    openForm(menu: MenuDto | null): void {
        this.editingMenu = menu;
        this.showForm    = true;
    }

    onSaved(): void {
        const wasEditing = !!this.editingMenu;
        this.showForm    = false;
        this.editingMenu = null;
        this.toast.success(wasEditing ? 'Menu updated.' : 'Menu created.');
        this.loadData();
    }

    confirmDelete(menu: MenuDto): void {
        this.confirmSvc.confirm({
            message: `Delete "<strong>${menu.title}</strong>"?<br><small>Child menus may also be affected.</small>`,
            header:  'Confirm Delete',
            icon:    'pi pi-exclamation-triangle',
            acceptButtonProps:  { severity: 'danger', label: 'Delete' },
            rejectButtonProps:  { severity: 'secondary', outlined: true, label: 'Cancel' },
            accept: () => {
                this.menuSvc.delete(menu.id).subscribe({
                    next: res => {
                        if (res.success) { this.toast.success('Menu deleted.'); this.loadData(); }
                        else this.toast.error(res.message);
                    },
                    error: () => this.toast.error('Delete failed.')
                });
            }
        });
    }
}
