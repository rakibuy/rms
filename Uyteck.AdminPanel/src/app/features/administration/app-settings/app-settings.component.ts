// ============================================================
// app-settings.component.ts
// Key-value runtime configuration panel.
// Grouped by category. Inline edit + add new + delete.
// ============================================================
import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule, ReactiveFormsModule, FormBuilder, Validators } from '@angular/forms';
import { HttpClient } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { TextareaModule } from 'primeng/textarea';
import { SelectModule } from 'primeng/select';
import { CheckboxModule } from 'primeng/checkbox';
import { TagModule } from 'primeng/tag';
import { DialogModule } from 'primeng/dialog';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { ConfirmationService } from 'primeng/api';
import { TooltipModule } from 'primeng/tooltip';
import { SkeletonModule } from 'primeng/skeleton';
import { environment } from '@/environments/environment';
import { API } from '@/app/core/constants/api-endpoints';
import { ApiResponse, PagedResult } from '@/app/core/models/api-response.model';
import { ToastService } from '@/app/core/services/toast.service';

interface AppSettingDto {
    id: number;
    settingKey: string;
    settingValue?: string;
    description?: string;
    category?: string;
    isEncrypted: boolean;
    isReadonly: boolean;
    createdAt: string;
    updatedAt?: string;
}

interface UpsertDto {
    settingKey: string;
    settingValue?: string;
    description?: string;
    category?: string;
    isEncrypted: boolean;
    isReadonly: boolean;
}

@Component({
    selector: 'app-app-settings',
    standalone: true,
    imports: [
        CommonModule, FormsModule, ReactiveFormsModule,
        ButtonModule, InputTextModule, TextareaModule, SelectModule,
        CheckboxModule, TagModule, DialogModule, ConfirmDialogModule,
        TooltipModule, SkeletonModule
    ],
    providers: [ConfirmationService],
    template: `
    <div class="settings-page">

        <!-- ── Header ── -->
        <div class="settings-header">
            <div>
                <h2 class="settings-title"><i class="pi pi-sliders-h"></i> App Settings</h2>
                <p class="settings-sub">Runtime configuration — changes take effect immediately without redeployment.</p>
            </div>
            <p-button label="Add Setting" icon="pi pi-plus" (onClick)="openForm(null)" />
        </div>

        <!-- ── Filter Bar ── -->
        <div class="settings-filter-bar">
            <input pInputText [(ngModel)]="searchText" placeholder="Search settings…"
                   class="filter-search" (keyup.enter)="load()" />
            <p-select [(ngModel)]="selectedCategory"
                      [options]="categoryOptions()"
                      placeholder="All Categories"
                      [showClear]="true"
                      optionLabel="label"
                      optionValue="value"
                      class="filter-cat" />
            <p-button label="Search" icon="pi pi-search" (onClick)="load()" />
            <p-button label="Reset" severity="secondary" [outlined]="true"
                      icon="pi pi-refresh" (onClick)="resetFilter()" />
        </div>

        <!-- ── Settings Table ── -->
        @if (loading()) {
            <div class="settings-skeleton">
                @for (i of [1,2,3,4,5]; track i) {
                    <div class="sk-row">
                        <p-skeleton width="20%" height="1rem" />
                        <p-skeleton width="30%" height="1rem" />
                        <p-skeleton width="40%" height="1rem" />
                        <p-skeleton width="10%" height="1rem" />
                    </div>
                }
            </div>
        } @else {
            <!-- Group by category -->
            @for (group of groupedSettings(); track group.category) {
                <div class="settings-group">
                    <div class="group-header">
                        <span class="group-badge"><i class="pi pi-folder mr-1"></i>{{ group.category }}</span>
                        <span class="group-count">{{ group.items.length }} settings</span>
                    </div>
                    <div class="settings-table-wrap">
                        <table class="settings-table">
                            <thead>
                                <tr>
                                    <th>Key</th>
                                    <th>Value</th>
                                    <th>Description</th>
                                    <th style="width:80px;text-align:center">Flags</th>
                                    <th style="width:90px;text-align:center">Actions</th>
                                </tr>
                            </thead>
                            <tbody>
                                @for (s of group.items; track s.id) {
                                    <tr>
                                        <td class="key-cell">
                                            <code class="key-code">{{ s.settingKey }}</code>
                                        </td>
                                        <td class="value-cell">
                                            @if (s.isEncrypted) {
                                                <span class="encrypted-value">••••••••</span>
                                            } @else {
                                                <span class="value-text" [title]="s.settingValue ?? ''">
                                                    {{ s.settingValue || '—' }}
                                                </span>
                                            }
                                        </td>
                                        <td class="desc-cell text-surface-500 text-xs">
                                            {{ s.description || '—' }}
                                        </td>
                                        <td class="flags-cell">
                                            @if (s.isEncrypted) {
                                                <span class="flag-tag encrypted" pTooltip="Value is encrypted" tooltipPosition="top">
                                                    <i class="pi pi-lock"></i>
                                                </span>
                                            }
                                            @if (s.isReadonly) {
                                                <span class="flag-tag readonly" pTooltip="Read-only" tooltipPosition="top">
                                                    <i class="pi pi-eye"></i>
                                                </span>
                                            }
                                        </td>
                                        <td class="actions-cell">
                                            <div class="flex justify-center gap-1">
                                                <p-button icon="pi pi-pencil" severity="secondary"
                                                          [text]="true" [rounded]="true" size="small"
                                                          pTooltip="Edit" (onClick)="openForm(s)"
                                                          [disabled]="s.isReadonly" />
                                                <p-button icon="pi pi-trash" severity="danger"
                                                          [text]="true" [rounded]="true" size="small"
                                                          pTooltip="Delete" (onClick)="confirmDelete(s)"
                                                          [disabled]="s.isReadonly" />
                                            </div>
                                        </td>
                                    </tr>
                                }
                            </tbody>
                        </table>
                    </div>
                </div>
            }

            @if (groupedSettings().length === 0) {
                <div class="empty-state">
                    <i class="pi pi-inbox"></i>
                    <p>No settings found. Add your first setting.</p>
                </div>
            }
        }

        <!-- ── Form Dialog ── -->
        <p-dialog
            [(visible)]="formVisible"
            [header]="editingItem ? 'Edit Setting' : 'Add New Setting'"
            [modal]="true"
            [style]="{ width: '520px', maxWidth: '95vw' }"
            (onHide)="closeForm()"
        >
            <form [formGroup]="form" (ngSubmit)="save()" class="flex flex-col gap-4 pt-1">

                <div>
                    <label class="form-label">Setting Key *</label>
                    <input pInputText formControlName="settingKey" class="w-full"
                           placeholder="e.g. Email:SmtpHost"
                           [readonly]="!!editingItem" />
                    <small class="text-surface-400 text-xs">Use Category:KeyName format for grouping</small>
                </div>

                <div>
                    <label class="form-label">Value</label>
                    <textarea pTextarea formControlName="settingValue" class="w-full"
                              rows="3" placeholder="Setting value"></textarea>
                </div>

                <div>
                    <label class="form-label">Description</label>
                    <input pInputText formControlName="description" class="w-full"
                           placeholder="What does this setting control?" />
                </div>

                <div>
                    <label class="form-label">Category</label>
                    <input pInputText formControlName="category" class="w-full"
                           placeholder="e.g. Email, Security, Payment" />
                </div>

                <div class="flex gap-6">
                    <div class="flex items-center gap-2">
                        <p-checkbox formControlName="isEncrypted" binary id="enc" />
                        <label for="enc" class="text-sm cursor-pointer">
                            Encrypted
                            <span class="text-xs text-surface-400 ml-1">(mask value in UI)</span>
                        </label>
                    </div>
                    <div class="flex items-center gap-2">
                        <p-checkbox formControlName="isReadonly" binary id="ro" />
                        <label for="ro" class="text-sm cursor-pointer">
                            Read-only
                            <span class="text-xs text-surface-400 ml-1">(prevent edits)</span>
                        </label>
                    </div>
                </div>

                <div class="flex justify-end gap-2 pt-2 border-t border-surface-200">
                    <p-button type="button" label="Cancel" severity="secondary" [outlined]="true"
                              (onClick)="closeForm()" />
                    <p-button type="submit" [label]="editingItem ? 'Update' : 'Create'"
                              icon="pi pi-check" [loading]="saving()" />
                </div>
            </form>
        </p-dialog>

        <p-confirmDialog />
    </div>
    `,
    styles: [`
        .settings-page { padding: 1.5rem; }

        /* ── Header ── */
        .settings-header {
            display: flex;
            align-items: flex-start;
            justify-content: space-between;
            margin-bottom: 1.25rem;
        }

        .settings-title {
            font-size: 1.25rem;
            font-weight: 700;
            margin: 0 0 0.25rem;
            display: flex;
            align-items: center;
            gap: 0.5rem;
            color: var(--text-color);
        }

        .settings-sub {
            font-size: 0.8125rem;
            color: var(--text-color-secondary);
            margin: 0;
        }

        /* ── Filter bar ── */
        .settings-filter-bar {
            display: flex;
            flex-wrap: wrap;
            gap: 0.625rem;
            margin-bottom: 1.25rem;
        }

        .filter-search { flex: 1; min-width: 200px; }
        .filter-cat    { width: 180px; }

        /* ── Group ── */
        .settings-group { margin-bottom: 1.5rem; }

        .group-header {
            display: flex;
            align-items: center;
            justify-content: space-between;
            padding: 0.5rem 0;
            border-bottom: 2px solid var(--primary-color);
            margin-bottom: 0.5rem;
        }

        .group-badge {
            display: inline-flex;
            align-items: center;
            font-size: 0.8125rem;
            font-weight: 700;
            color: var(--primary-color);
        }

        .group-count {
            font-size: 0.75rem;
            color: var(--text-color-secondary);
        }

        /* ── Table ── */
        .settings-table-wrap {
            background: var(--surface-card);
            border: 1px solid var(--surface-border);
            border-radius: 10px;
            overflow: hidden;
        }

        .settings-table {
            width: 100%;
            border-collapse: collapse;
        }

        .settings-table th {
            background: var(--surface-ground);
            font-size: 0.75rem;
            font-weight: 600;
            color: var(--text-color-secondary);
            padding: 0.625rem 1rem;
            text-align: left;
            border-bottom: 1px solid var(--surface-border);
        }

        .settings-table td {
            padding: 0.625rem 1rem;
            border-bottom: 1px solid var(--surface-border);
            vertical-align: middle;
        }

        .settings-table tr:last-child td { border-bottom: none; }
        .settings-table tr:hover td { background: var(--surface-hover); }

        .key-code {
            font-size: 0.75rem;
            font-family: 'Courier New', monospace;
            background: var(--surface-ground);
            padding: 0.2rem 0.4rem;
            border-radius: 4px;
            color: var(--primary-color);
        }

        .value-text {
            font-size: 0.8125rem;
            max-width: 250px;
            display: block;
            overflow: hidden;
            text-overflow: ellipsis;
            white-space: nowrap;
        }

        .encrypted-value {
            font-size: 0.875rem;
            letter-spacing: 0.1em;
            color: var(--text-color-secondary);
        }

        .desc-cell { max-width: 250px; }

        /* ── Flags ── */
        .flags-cell { text-align: center; }

        .flag-tag {
            display: inline-flex;
            align-items: center;
            justify-content: center;
            width: 1.5rem;
            height: 1.5rem;
            border-radius: 50%;
            font-size: 0.7rem;
            cursor: default;
        }

        .flag-tag.encrypted { background: #fee2e2; color: #dc2626; }
        .flag-tag.readonly  { background: #fef9c3; color: #ca8a04; }

        /* ── Empty state ── */
        .empty-state {
            text-align: center;
            padding: 4rem 1rem;
            color: var(--text-color-secondary);
        }

        .empty-state i { font-size: 3rem; display: block; margin-bottom: 0.75rem; }

        /* ── Skeleton ── */
        .settings-skeleton { display: flex; flex-direction: column; gap: 0.75rem; }
        .sk-row { display: flex; gap: 1rem; padding: 0.75rem 0; border-bottom: 1px solid var(--surface-border); }

        /* ── Form label ── */
        .form-label { display: block; font-size: 0.875rem; font-weight: 500; margin-bottom: 0.35rem; }
    `]
})
export class AppSettingsComponent implements OnInit {
    private http    = inject(HttpClient);
    private fb      = inject(FormBuilder);
    private toast   = inject(ToastService);
    private confirm = inject(ConfirmationService);
    private base    = environment.apiBaseUrl;

    items           = signal<AppSettingDto[]>([]);
    categoryOptions = signal<{ label: string; value: string }[]>([]);
    loading         = signal<boolean>(false);
    saving          = signal<boolean>(false);

    searchText       = '';
    selectedCategory = '';
    formVisible      = false;
    editingItem: AppSettingDto | null = null;

    form = this.fb.group({
        settingKey:   ['', Validators.required],
        settingValue: [''],
        description:  [''],
        category:     [''],
        isEncrypted:  [false],
        isReadonly:   [false]
    });

    // Group items by category for display
    groupedSettings = () => {
        const map = new Map<string, AppSettingDto[]>();
        for (const item of this.items()) {
            const cat = item.category || 'General';
            if (!map.has(cat)) map.set(cat, []);
            map.get(cat)!.push(item);
        }
        return Array.from(map.entries())
            .sort(([a], [b]) => a.localeCompare(b))
            .map(([category, items]) => ({ category, items }));
    };

    ngOnInit(): void {
        this.loadCategories();
        this.load();
    }

    async load(): Promise<void> {
        this.loading.set(true);
        try {
            const res = await firstValueFrom(
                this.http.post<ApiResponse<PagedResult<AppSettingDto>>>(
                    `${this.base}${API.APP_SETTINGS.LIST}`,
                    { search: this.searchText, category: this.selectedCategory, page: 1, pageSize: 200 }
                )
            );
            if (res.success && res.data) {
                this.items.set(res.data.items);
            }
        } finally {
            this.loading.set(false);
        }
    }

    async loadCategories(): Promise<void> {
        const res = await firstValueFrom(
            this.http.get<ApiResponse<string[]>>(`${this.base}${API.APP_SETTINGS.CATEGORIES}`)
        );
        if (res.success && res.data) {
            this.categoryOptions.set(res.data.map(c => ({ label: c, value: c })));
        }
    }

    resetFilter(): void {
        this.searchText = '';
        this.selectedCategory = '';
        this.load();
    }

    openForm(item: AppSettingDto | null): void {
        this.editingItem = item;
        if (item) {
            this.form.patchValue({
                settingKey:   item.settingKey,
                settingValue: item.settingValue ?? '',
                description:  item.description ?? '',
                category:     item.category ?? '',
                isEncrypted:  item.isEncrypted,
                isReadonly:   item.isReadonly
            });
            this.form.get('settingKey')!.disable();
        } else {
            this.form.reset({ isEncrypted: false, isReadonly: false });
            this.form.get('settingKey')!.enable();
        }
        this.formVisible = true;
    }

    closeForm(): void {
        this.formVisible = false;
        this.editingItem = null;
        this.form.reset({ isEncrypted: false, isReadonly: false });
        this.form.get('settingKey')!.enable();
    }

    async save(): Promise<void> {
        if (this.form.invalid) { this.form.markAllAsTouched(); return; }
        this.saving.set(true);

        const v   = this.form.getRawValue();
        const dto: UpsertDto = {
            settingKey:   v.settingKey!,
            settingValue: v.settingValue ?? undefined,
            description:  v.description ?? undefined,
            category:     v.category ?? undefined,
            isEncrypted:  !!v.isEncrypted,
            isReadonly:   !!v.isReadonly
        };

        try {
            const res = await firstValueFrom(
                this.http.post<ApiResponse<AppSettingDto>>(`${this.base}${API.APP_SETTINGS.UPSERT}`, dto)
            );
            if (res.success) {
                this.toast.success(this.editingItem ? 'Setting updated.' : 'Setting created.');
                this.closeForm();
                await this.load();
                await this.loadCategories();
            } else {
                this.toast.error(res.message);
            }
        } catch {
            this.toast.error('Failed to save setting.');
        } finally {
            this.saving.set(false);
        }
    }

    confirmDelete(item: AppSettingDto): void {
        this.confirm.confirm({
            message: `Delete setting <strong>${item.settingKey}</strong>?`,
            header: 'Confirm Delete',
            icon: 'pi pi-trash',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => this.deleteSetting(item)
        });
    }

    async deleteSetting(item: AppSettingDto): Promise<void> {
        try {
            const res = await firstValueFrom(
                this.http.delete<ApiResponse<boolean>>(`${this.base}${API.APP_SETTINGS.DELETE(item.id)}`)
            );
            if (res.success) {
                this.toast.success('Setting deleted.');
                await this.load();
            } else {
                this.toast.error(res.message);
            }
        } catch {
            this.toast.error('Failed to delete setting.');
        }
    }
}
