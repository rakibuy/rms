// ============================================================
// audit-log.component.ts
// Shows a filterable, paginated table of audit log entries.
// Columns: Time | User | Action | Table | Record ID | IP
// ============================================================
import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { HttpClient } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { SkeletonModule } from 'primeng/skeleton';
import { TooltipModule } from 'primeng/tooltip';
import { DatePickerModule } from 'primeng/datepicker';
import { DialogModule } from 'primeng/dialog';
import { environment } from '@/environments/environment';
import { API } from '@/app/core/constants/api-endpoints';
import { ApiResponse, PagedResult } from '@/app/core/models/api-response.model';

interface AuditLogDto {
    id: number;
    userId?: number;
    userName?: string;
    action: string;
    tableName: string;
    recordId?: number;
    oldValues?: string;
    newValues?: string;
    ipAddress?: string;
    createdAt?: string;
}

interface AuditLogFilter {
    search?: string;
    action?: string;
    tableName?: string;
    fromDate?: Date;
    toDate?: Date;
    page: number;
    pageSize: number;
}

@Component({
    selector: 'app-audit-log',
    standalone: true,
    imports: [
        CommonModule, FormsModule,
        ButtonModule, InputTextModule, SelectModule,
        TableModule, TagModule, SkeletonModule, TooltipModule,
        DatePickerModule, DialogModule
    ],
    template: `
    <div class="audit-page">

        <!-- ── Page Header ── -->
        <div class="audit-header">
            <div>
                <h2 class="audit-title"><i class="pi pi-history"></i> Audit Log</h2>
                <p class="audit-sub">Track every action — who did what, when, and from where.</p>
            </div>
        </div>

        <!-- ── Filter Bar ── -->
        <div class="audit-filter-bar">
            <input pInputText [(ngModel)]="filter.search"
                   placeholder="Search by user, action or table…"
                   class="filter-search"
                   (keyup.enter)="load()" />

            <p-select [(ngModel)]="filter.action"
                      [options]="actionOptions"
                      placeholder="All Actions"
                      [showClear]="true"
                      class="filter-select" />

            <p-datepicker [(ngModel)]="filter.fromDate"
                          placeholder="From date"
                          [showButtonBar]="true"
                          dateFormat="yy-mm-dd"
                          class="filter-date" />

            <p-datepicker [(ngModel)]="filter.toDate"
                          placeholder="To date"
                          [showButtonBar]="true"
                          dateFormat="yy-mm-dd"
                          class="filter-date" />

            <p-button label="Search" icon="pi pi-search" (onClick)="load()" />
            <p-button label="Reset" severity="secondary" [outlined]="true"
                      icon="pi pi-refresh" (onClick)="resetFilter()" />
        </div>

        <!-- ── Table ── -->
        <div class="audit-table-wrap">
            <p-table
                [value]="logs()"
                [loading]="loading()"
                [rows]="filter.pageSize"
                [totalRecords]="totalCount()"
                [lazy]="true"
                (onLazyLoad)="onLazyLoad($event)"
                [paginator]="true"
                [rowsPerPageOptions]="[10,20,50]"
                [showCurrentPageReport]="true"
                currentPageReportTemplate="Showing {first} to {last} of {totalRecords} entries"
                styleClass="p-datatable-sm p-datatable-striped"
                [scrollable]="true"
            >
                <ng-template pTemplate="header">
                    <tr>
                        <th style="width:150px">Time</th>
                        <th style="width:130px">User</th>
                        <th style="width:100px">Action</th>
                        <th style="width:140px">Table</th>
                        <th style="width:90px">Record ID</th>
                        <th style="width:120px">IP Address</th>
                        <th>Details</th>
                    </tr>
                </ng-template>

                <ng-template pTemplate="body" let-log>
                    <tr>
                        <td class="text-xs text-surface-500">
                            {{ log.createdAt | date:'dd MMM yy, HH:mm' }}
                        </td>
                        <td>
                            @if (log.userName) {
                                <span class="user-chip">
                                    <i class="pi pi-user text-xs mr-1"></i>{{ log.userName }}
                                </span>
                            } @else {
                                <span class="text-surface-400 text-xs">System</span>
                            }
                        </td>
                        <td>
                            <span class="action-tag" [class]="'action-' + log.action.toLowerCase()">
                                {{ log.action }}
                            </span>
                        </td>
                        <td class="font-mono text-xs">{{ log.tableName }}</td>
                        <td class="text-xs text-center">{{ log.recordId ?? '—' }}</td>
                        <td class="font-mono text-xs text-surface-500">{{ log.ipAddress ?? '—' }}</td>
                        <td>
                            @if (log.oldValues || log.newValues) {
                                <p-button
                                    label="View"
                                    icon="pi pi-eye"
                                    severity="secondary"
                                    [outlined]="true"
                                    size="small"
                                    (onClick)="openDetail(log)"
                                />
                            } @else {
                                <span class="text-surface-400 text-xs">—</span>
                            }
                        </td>
                    </tr>
                </ng-template>

                <ng-template pTemplate="emptymessage">
                    <tr>
                        <td colspan="7" class="text-center text-surface-400 py-8">
                            <i class="pi pi-inbox text-3xl block mb-2"></i>
                            No audit log entries found.
                        </td>
                    </tr>
                </ng-template>
            </p-table>
        </div>

        <!-- ── Detail Dialog ── -->
        <p-dialog
            [(visible)]="detailVisible"
            [header]="'Log Detail — ' + (selectedLog?.action ?? '')"
            [modal]="true"
            [style]="{ width: '720px', maxWidth: '95vw' }"
        >
            @if (selectedLog) {
                <div class="detail-grid">
                    <div class="detail-section">
                        <h4>Before (Old Values)</h4>
                        <pre class="json-pre">{{ formatJson(selectedLog.oldValues) }}</pre>
                    </div>
                    <div class="detail-section">
                        <h4>After (New Values)</h4>
                        <pre class="json-pre">{{ formatJson(selectedLog.newValues) }}</pre>
                    </div>
                </div>
            }
        </p-dialog>

    </div>
    `,
    styles: [`
        .audit-page { padding: 1.5rem; }

        .audit-header {
            display: flex;
            align-items: flex-start;
            justify-content: space-between;
            margin-bottom: 1.25rem;
        }

        .audit-title {
            font-size: 1.25rem;
            font-weight: 700;
            margin: 0 0 0.25rem;
            display: flex;
            align-items: center;
            gap: 0.5rem;
            color: var(--text-color);
        }

        .audit-sub {
            font-size: 0.8125rem;
            color: var(--text-color-secondary);
            margin: 0;
        }

        .audit-filter-bar {
            display: flex;
            flex-wrap: wrap;
            gap: 0.625rem;
            margin-bottom: 1rem;
        }

        .filter-search { flex: 1; min-width: 220px; }
        .filter-select { width: 160px; }
        .filter-date   { width: 145px; }

        .audit-table-wrap {
            background: var(--surface-card);
            border-radius: 12px;
            border: 1px solid var(--surface-border);
            overflow: hidden;
        }

        /* ── Action tag ── */
        .action-tag {
            display: inline-block;
            font-size: 0.65rem;
            font-weight: 700;
            padding: 0.2rem 0.5rem;
            border-radius: 999px;
            text-transform: uppercase;
            letter-spacing: 0.03em;
        }

        .action-create  { background: #dcfce7; color: #16a34a; }
        .action-insert  { background: #dcfce7; color: #16a34a; }
        .action-update  { background: #fef9c3; color: #ca8a04; }
        .action-delete  { background: #fee2e2; color: #dc2626; }
        .action-login   { background: #dbeafe; color: #1d4ed8; }
        .action-logout  { background: #f3e8ff; color: #7c3aed; }
        .action-approve { background: #e0f2fe; color: #0284c7; }
        .action-export  { background: #fce7f3; color: #db2777; }

        /* ── User chip ── */
        .user-chip {
            display: inline-flex;
            align-items: center;
            background: var(--surface-100);
            border-radius: 999px;
            padding: 0.15rem 0.5rem;
            font-size: 0.75rem;
            font-weight: 500;
        }

        /* ── Detail dialog ── */
        .detail-grid {
            display: grid;
            grid-template-columns: 1fr 1fr;
            gap: 1rem;
        }

        .detail-section h4 {
            font-size: 0.8125rem;
            font-weight: 600;
            margin: 0 0 0.5rem;
            color: var(--text-color-secondary);
        }

        .json-pre {
            background: var(--surface-ground);
            border: 1px solid var(--surface-border);
            border-radius: 8px;
            padding: 0.75rem;
            font-size: 0.7rem;
            font-family: 'Courier New', monospace;
            white-space: pre-wrap;
            word-break: break-all;
            max-height: 300px;
            overflow-y: auto;
            margin: 0;
            color: var(--text-color);
        }
    `]
})
export class AuditLogComponent implements OnInit {
    private http = inject(HttpClient);
    private base = environment.apiBaseUrl;

    logs       = signal<AuditLogDto[]>([]);
    totalCount = signal<number>(0);
    loading    = signal<boolean>(false);

    filter: AuditLogFilter = { page: 1, pageSize: 20 };

    // Detail dialog
    detailVisible = false;
    selectedLog: AuditLogDto | null = null;

    readonly actionOptions = [
        { label: 'CREATE',  value: 'CREATE'  },
        { label: 'UPDATE',  value: 'UPDATE'  },
        { label: 'DELETE',  value: 'DELETE'  },
        { label: 'LOGIN',   value: 'LOGIN'   },
        { label: 'LOGOUT',  value: 'LOGOUT'  },
        { label: 'EXPORT',  value: 'EXPORT'  },
        { label: 'APPROVE', value: 'APPROVE' },
    ];

    ngOnInit(): void { this.load(); }

    async load(): Promise<void> {
        this.loading.set(true);
        try {
            const body = {
                search:    this.filter.search,
                action:    this.filter.action,
                fromDate:  this.filter.fromDate?.toISOString(),
                toDate:    this.filter.toDate?.toISOString(),
                page:      this.filter.page,
                pageSize:  this.filter.pageSize
            };
            const res = await firstValueFrom(
                this.http.post<ApiResponse<PagedResult<AuditLogDto>>>(
                    `${this.base}${API.AUDIT_LOG.LIST}`, body
                )
            );
            if (res.success && res.data) {
                this.logs.set(res.data.items);
                this.totalCount.set(res.data.totalCount);
            }
        } finally {
            this.loading.set(false);
        }
    }

    onLazyLoad(event: any): void {
        this.filter.page     = Math.floor(event.first / event.rows) + 1;
        this.filter.pageSize = event.rows;
        this.load();
    }

    resetFilter(): void {
        this.filter = { page: 1, pageSize: 20 };
        this.load();
    }

    openDetail(log: AuditLogDto): void {
        this.selectedLog  = log;
        this.detailVisible = true;
    }

    formatJson(json?: string): string {
        if (!json) return '—';
        try { return JSON.stringify(JSON.parse(json), null, 2); }
        catch { return json; }
    }
}
