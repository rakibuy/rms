import {
    Component, input, output, model, computed, inject, OnInit
} from '@angular/core';
import { CommonModule, DatePipe, CurrencyPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { TableModule, TableLazyLoadEvent } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { TagModule } from 'primeng/tag';
import { CheckboxModule } from 'primeng/checkbox';
import { TooltipModule } from 'primeng/tooltip';
import { SkeletonModule } from 'primeng/skeleton';
import { UyteckColumn, UyteckTableConfig } from '@/app/shared/models/table.models';
import { AuthService } from '@/app/core/services/auth.service';

@Component({
    selector: 'uyteck-table',
    standalone: true,
    imports: [
        CommonModule, FormsModule, DatePipe, CurrencyPipe,
        TableModule, ButtonModule, InputTextModule,
        IconFieldModule, InputIconModule, TagModule,
        CheckboxModule, TooltipModule, SkeletonModule
    ],
    template: `
        <div class="uyteck-table-wrapper">

            <!-- Toolbar -->
            <div class="uyteck-table-toolbar" *ngIf="cfg().title || cfg().globalFilter || cfg().addButton || cfg().exportable">
                <div class="toolbar-left">
                    @if (cfg().title) {
                        <h3 class="table-title">{{ cfg().title }}</h3>
                    }
                </div>
                <div class="toolbar-right">
                    @if (cfg().globalFilter) {
                        <p-iconfield>
                            <p-inputicon styleClass="pi pi-search" />
                            <input
                                pInputText
                                type="text"
                                [(ngModel)]="globalFilterValue"
                                (input)="dt.filterGlobal(globalFilterValue, 'contains')"
                                placeholder="Search..."
                                class="table-search-input"
                            />
                        </p-iconfield>
                    }
                    @if (cfg().exportable) {
                        <p-button icon="pi pi-download" label="Export" severity="secondary"
                                  size="small" (onClick)="exportCSV()" [outlined]="true" />
                    }
                    @if (cfg().addButton && canCreate()) {
                        <p-button icon="pi pi-plus" [label]="cfg().addButtonLabel ?? 'Add New'"
                                  size="small" (onClick)="onAddClick.emit()" />
                    }
                </div>
            </div>

            <!-- Table -->
            <p-table
                #dt
                [value]="data()"
                [columns]="dataColumns()"
                [loading]="loading()"
                [paginator]="cfg().paginator ?? true"
                [rows]="cfg().rows ?? 10"
                [rowsPerPageOptions]="cfg().rowsPerPageOptions ?? [5, 10, 25, 50]"
                [totalRecords]="cfg().totalRecords ?? data().length"
                [lazy]="cfg().lazy ?? false"
                (onLazyLoad)="onLazyLoad.emit($event)"
                [sortField]="cfg().sortField ?? ''"
                [sortOrder]="cfg().sortOrder ?? 1"
                [globalFilterFields]="cfg().globalFilterFields ?? []"
                [selectionMode]="cfg().selectionMode ?? null"
                [(selection)]="selectedRows"
                (onRowSelect)="onRowSelect.emit($event.data)"
                (onRowUnselect)="onRowUnselect.emit($event.data)"
                [stripedRows]="cfg().striped ?? true"
                [showGridlines]="cfg().showGridlines ?? false"
                [size]="cfg().size"
                [scrollable]="true"
                scrollHeight="flex"
                styleClass="uyteck-datatable"
                [showCurrentPageReport]="true"
                currentPageReportTemplate="{first} - {last} of {totalRecords}"
                dataKey="id"
            >
                <!-- Header -->
                <ng-template pTemplate="header">
                    <tr>
                        @if (cfg().selectionMode === 'multiple') {
                            <th style="width: 3rem">
                                <p-tableHeaderCheckbox />
                            </th>
                        }
                        @for (col of dataColumns(); track col.field) {
                            <th
                                [pSortableColumn]="col.sortable ? col.field : ''"
                                [style.width]="col.width"
                                [style.min-width]="col.minWidth ?? '8rem'"
                                [style.text-align]="col.align ?? 'left'"
                                [class.hide-mobile]="col.hideOnMobile"
                            >
                                {{ col.header }}
                                @if (col.sortable) {
                                    <p-sortIcon [field]="col.field" />
                                }
                                @if (col.filterable) {
                                    <p-columnFilter [field]="col.field" display="menu" />
                                }
                            </th>
                        }
                        @if (hasActions()) {
                            <th style="width: 8rem; text-align: center;">Actions</th>
                        }
                    </tr>
                </ng-template>

                <!-- Body -->
                <ng-template pTemplate="body" let-row>
                    <tr
                        [class.p-highlight]="isSelected(row)"
                        [pSelectableRow]="cfg().selectionMode ? row : undefined"
                        [pSelectableRowDisabled]="!cfg().selectionMode"
                    >
                        @if (cfg().selectionMode === 'multiple') {
                            <td style="width: 3rem">
                                <p-tableCheckbox [value]="row" />
                            </td>
                        }
                        @for (col of dataColumns(); track col.field) {
                            <td
                                [style.text-align]="col.align ?? 'left'"
                                [class.hide-mobile]="col.hideOnMobile"
                            >
                                @switch (col.type) {
                                    @case ('date') {
                                        {{ row[col.field] | date: (col.dateFormat ?? 'dd MMM yyyy') }}
                                    }
                                    @case ('currency') {
                                        {{ row[col.field] | currency: (col.currencyCode ?? 'USD') }}
                                    }
                                    @case ('boolean') {
                                        <i class="pi" [ngClass]="row[col.field] ? 'pi-check-circle text-green-500' : 'pi-times-circle text-red-400'"></i>
                                    }
                                    @case ('badge') {
                                        <p-tag
                                            [value]="col.formatter ? col.formatter(row[col.field], row) : row[col.field]"
                                            [severity]="col.badgeSeverity ? col.badgeSeverity(row[col.field], row) : 'info'"
                                        />
                                    }
                                    @default {
                                        {{ col.formatter ? col.formatter(row[col.field], row) : row[col.field] }}
                                    }
                                }
                            </td>
                        }
                        @if (hasActions()) {
                            <td style="text-align: center;">
                                <div class="row-actions">
                                    @if (cfg().showEditAction !== false && canEdit()) {
                                        <button class="action-btn edit-btn"
                                                (click)="onRowEdit.emit(row)"
                                                pTooltip="Edit" tooltipPosition="top">
                                            <i class="pi pi-pencil"></i>
                                        </button>
                                    }
                                    @if (cfg().showDeleteAction !== false && canDelete()) {
                                        <button class="action-btn delete-btn"
                                                (click)="onRowDelete.emit(row)"
                                                pTooltip="Delete" tooltipPosition="top">
                                            <i class="pi pi-trash"></i>
                                        </button>
                                    }
                                </div>
                            </td>
                        }
                    </tr>
                </ng-template>

                <!-- Empty state -->
                <ng-template pTemplate="emptymessage">
                    <tr>
                        <td [colSpan]="totalColumnCount()" class="empty-state">
                            <div class="empty-state-inner">
                                <i class="pi pi-inbox empty-icon"></i>
                                <span>No records found</span>
                            </div>
                        </td>
                    </tr>
                </ng-template>

                <!-- Loading skeleton -->
                <ng-template pTemplate="loadingbody">
                    @for (_ of skeletonRows; track $index) {
                        <tr>
                            @for (col of dataColumns(); track col.field) {
                                <td><p-skeleton height="2rem" /></td>
                            }
                            @if (hasActions()) {
                                <td><p-skeleton height="2rem" /></td>
                            }
                        </tr>
                    }
                </ng-template>
            </p-table>
        </div>
    `,
    styles: [`
        .uyteck-table-wrapper {
            display: flex;
            flex-direction: column;
            height: 100%;
            background: var(--surface-card);
            border-radius: var(--content-border-radius);
            border: 1px solid var(--surface-border);
            overflow: hidden;
        }

        .uyteck-table-toolbar {
            display: flex;
            align-items: center;
            justify-content: space-between;
            padding: 0.875rem 1.25rem;
            border-bottom: 1px solid var(--surface-border);
            gap: 0.75rem;
            flex-wrap: wrap;
        }

        .toolbar-left { display: flex; align-items: center; gap: 0.75rem; }
        .toolbar-right { display: flex; align-items: center; gap: 0.5rem; flex-wrap: wrap; }

        .table-title {
            margin: 0;
            font-size: 1rem;
            font-weight: 700;
            color: var(--text-color);
        }

        .table-search-input { height: 2.25rem; font-size: 0.875rem; }

        .uyteck-datatable { border: none !important; }

        .row-actions {
            display: flex;
            gap: 0.25rem;
            justify-content: center;
        }

        .action-btn {
            width: 2rem;
            height: 2rem;
            border-radius: 50%;
            border: none;
            cursor: pointer;
            display: flex;
            align-items: center;
            justify-content: center;
            font-size: 0.8rem;
            transition: background-color 0.2s, color 0.2s;
            background: transparent;
        }

        .edit-btn {
            color: var(--p-primary-color);
        }
        .edit-btn:hover { background-color: color-mix(in srgb, var(--p-primary-color) 12%, transparent); }

        .delete-btn {
            color: var(--p-red-500, #ef4444);
        }
        .delete-btn:hover { background-color: color-mix(in srgb, var(--p-red-500, #ef4444) 12%, transparent); }

        .empty-state { padding: 3rem; }
        .empty-state-inner {
            display: flex;
            flex-direction: column;
            align-items: center;
            gap: 0.75rem;
            color: var(--text-color-secondary);
        }
        .empty-icon { font-size: 2.5rem; opacity: 0.4; }

        @media (max-width: 768px) {
            .hide-mobile { display: none !important; }
        }
    `]
})
export class UyteckTable implements OnInit {
    private authSvc = inject(AuthService);

    columns      = input<UyteckColumn[]>([]);
    data         = input<any[]>([]);
    loading      = input<boolean>(false);
    config       = input<UyteckTableConfig>({});
    selectedRows = model<any[]>([]);
    /** Pass the menu's URL (e.g. '/users') to enable permission-based button visibility.
     *  If omitted, buttons are shown based on config alone (backward-compatible). */
    menuUrl      = input<string>('');

    onLazyLoad    = output<TableLazyLoadEvent>();
    onRowSelect   = output<any>();
    onRowUnselect = output<any>();
    onAddClick    = output<void>();
    onRowEdit     = output<any>();
    onRowDelete   = output<any>();

    globalFilterValue = '';
    readonly skeletonRows = Array(5);

    /** True when user has CREATE permission (or no menuUrl provided = show all) */
    canCreate = computed(() =>
        !this.menuUrl() || this.authSvc.hasPermission(this.menuUrl(), 'CREATE')
    );
    /** True when user has UPDATE permission (or no menuUrl provided) */
    canEdit = computed(() =>
        !this.menuUrl() || this.authSvc.hasPermission(this.menuUrl(), 'UPDATE')
    );
    /** True when user has DELETE permission (or no menuUrl provided) */
    canDelete = computed(() =>
        !this.menuUrl() || this.authSvc.hasPermission(this.menuUrl(), 'DELETE')
    );

    cfg = computed<UyteckTableConfig>(() => ({
        paginator:        true,
        rows:             10,
        rowsPerPageOptions: [5, 10, 25, 50],
        globalFilter:     true,
        striped:          true,
        size:             'small',
        showEditAction:   true,
        showDeleteAction: true,
        addButtonLabel:   'Add New',
        ...this.config()
    }));

    /** Columns without the sentinel 'actions' type — those are handled by hasActions() */
    dataColumns = computed(() =>
        this.columns().filter(c => c.type !== 'actions')
    );

    hasActions = computed(() =>
        (this.cfg().showEditAction !== false && this.canEdit()) ||
        (this.cfg().showDeleteAction !== false && this.canDelete())
    );

    totalColumnCount = computed(() => {
        let count = this.dataColumns().length;
        if (this.cfg().selectionMode === 'multiple') count++;
        if (this.hasActions()) count++;
        return count;
    });

    ngOnInit(): void {}

    isSelected(row: any): boolean {
        const selected = this.selectedRows();
        // PrimeNG binds a single object (not an array) to [(selection)] when selectionMode='single'.
        if (Array.isArray(selected)) {
            return selected.some(r => r === row || r?.id === row?.id);
        }
        return !!selected && (selected === row || (selected as any)?.id === row?.id);
    }

    exportCSV(): void {
        const headers = this.dataColumns().map(c => c.header).join(',');
        const rows = this.data().map(row =>
            this.dataColumns().map(c => `"${row[c.field] ?? ''}"`).join(',')
        );
        const csv  = [headers, ...rows].join('\n');
        const blob = new Blob([csv], { type: 'text/csv' });
        const url  = URL.createObjectURL(blob);
        const a    = document.createElement('a');
        a.href     = url;
        a.download = `${this.cfg().title ?? 'export'}.csv`;
        a.click();
        URL.revokeObjectURL(url);
    }
}
