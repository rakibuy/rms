import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { ConfirmationService } from 'primeng/api';
import { UyteckTable } from '@/app/shared/components/uyteck-table/uyteck-table';
import { ConfirmDialogComponent } from '@/app/shared/components/confirm-dialog/confirm-dialog.component';
import { UyteckColumn, UyteckTableConfig } from '@/app/shared/models/table.models';
import { SystemBackupService } from '../services/system-backup.service';
import { BackupFileDto } from '../models/system-backup.models';
import { ToastService } from '@/app/core/services/toast.service';

@Component({
    selector: 'app-system-backup-list',
    standalone: true,
    imports: [
        CommonModule, FormsModule, UyteckTable, ButtonModule, DialogModule,
        InputTextModule, ConfirmDialogComponent
    ],
    providers: [ConfirmationService],
    template: `
        <div class="card p-4">
            <div class="mb-4 rounded-border border border-red-200 dark:border-red-900 bg-red-50 dark:bg-red-950/30 p-3 text-sm text-surface-700 dark:text-surface-200">
                <i class="pi pi-exclamation-triangle text-red-500 mr-2"></i>
                <strong>SuperAdmin only.</strong> Backups run real <code>pg_dump</code> against the live database.
                Restoring a backup <strong>replaces all current data</strong> with the backup's contents — this cannot be undone.
            </div>

            <div class="flex justify-between items-center mb-4">
                <h2 class="text-xl font-semibold text-surface-900 dark:text-surface-0">Database Backups</h2>
                <p-button label="Create Backup Now" icon="pi pi-database" [loading]="creating()" (onClick)="createBackup()" />
            </div>

            <uyteck-table
                [columns]="columns"
                [data]="backups()"
                [config]="tableConfig"
                [loading]="loading()"
                [(selectedRows)]="selectedRows"
                menuUrl="/system-backup"
            />

            @if (selectedRows[0]; as selectedRow) {
                <div class="flex gap-2 mt-3">
                    <p-button label="Download" icon="pi pi-download" severity="secondary" [outlined]="true"
                              (onClick)="download(selectedRow)" />
                    <p-button label="Restore This Backup" icon="pi pi-exclamation-triangle" severity="danger"
                              (onClick)="openRestoreDialog(selectedRow)" />
                </div>
            }
        </div>

        <p-dialog
            [(visible)]="showRestoreDialog"
            header="Restore Database"
            [modal]="true"
            [style]="{width: '480px'}"
            [draggable]="false"
        >
            @if (restoreTarget) {
                <div class="flex flex-col gap-4">
                    <div class="rounded-border border border-red-300 dark:border-red-800 bg-red-50 dark:bg-red-950/40 p-3 text-sm text-surface-700 dark:text-surface-200">
                        <i class="pi pi-exclamation-triangle text-red-500 mr-2"></i>
                        You are about to restore <strong>{{ restoreTarget.fileName }}</strong>.
                        <strong>All current data will be permanently replaced.</strong> This action cannot be undone.
                    </div>
                    <div>
                        <label class="block text-sm font-medium mb-1">Type <strong>RESTORE</strong> to confirm</label>
                        <input pInputText [(ngModel)]="confirmationPhrase" class="w-full" placeholder="RESTORE" />
                    </div>
                    <div class="flex justify-end gap-2 pt-2 border-t border-surface-200 dark:border-surface-700">
                        <p-button label="Cancel" severity="secondary" [outlined]="true"
                                  (onClick)="closeRestoreDialog()" [disabled]="restoring()" />
                        <p-button label="Restore Database" severity="danger" icon="pi pi-exclamation-triangle"
                                  [loading]="restoring()" [disabled]="confirmationPhrase !== 'RESTORE'"
                                  (onClick)="confirmRestore()" />
                    </div>
                </div>
            }
        </p-dialog>

        <app-confirm-dialog />
    `
})
export class SystemBackupListComponent implements OnInit {
    private backupSvc  = inject(SystemBackupService);
    private toast      = inject(ToastService);
    private confirmSvc = inject(ConfirmationService);

    backups   = signal<BackupFileDto[]>([]);
    loading   = signal(true);
    creating  = signal(false);
    restoring = signal(false);

    selectedRows: BackupFileDto[] = [];

    showRestoreDialog = false;
    restoreTarget: BackupFileDto | null = null;
    confirmationPhrase = '';

    readonly columns: UyteckColumn[] = [
        { field: 'fileName',     header: 'File Name',  sortable: false, minWidth: '260px' },
        {
            field: 'sizeBytes', header: 'Size', minWidth: '110px', align: 'right',
            formatter: (val: number) => `${(val / 1024).toFixed(1)} KB`
        },
        { field: 'backupMethod', header: 'Method', type: 'badge', minWidth: '100px', align: 'center', badgeSeverity: () => 'info' },
        { field: 'createdAt',    header: 'Created', type: 'date', dateFormat: 'dd MMM yyyy HH:mm', minWidth: '170px' }
    ];

    tableConfig: UyteckTableConfig = {
        title:            'Backup Files',
        lazy:             false,
        globalFilter:     false,
        addButton:        false,
        showEditAction:   false,
        showDeleteAction: false,
        selectionMode:    'single',
        striped:          true,
        rows:             10
    };

    ngOnInit(): void { this.loadData(); }

    private loadData(): void {
        this.loading.set(true);
        this.backupSvc.listBackups().subscribe({
            next: res => {
                if (res.success) this.backups.set(res.data);
                this.loading.set(false);
            },
            error: () => this.loading.set(false)
        });
    }

    createBackup(): void {
        this.creating.set(true);
        this.backupSvc.createBackup().subscribe({
            next: res => {
                this.creating.set(false);
                if (res.success) {
                    this.toast.success(`Backup created: ${res.data.fileName} (${(res.data.sizeBytes / 1024).toFixed(1)} KB)`);
                    this.loadData();
                } else {
                    this.toast.error(res.message || 'Backup failed.');
                }
            },
            error: (err) => { this.creating.set(false); this.toast.error(err?.error?.message || 'Backup failed.'); }
        });
    }

    download(row: BackupFileDto): void {
        this.backupSvc.downloadBackup(row.fileName).subscribe({
            next: blob => {
                const url = window.URL.createObjectURL(blob);
                const a = document.createElement('a');
                a.href = url;
                a.download = row.fileName;
                a.click();
                window.URL.revokeObjectURL(url);
            },
            error: () => this.toast.error('Failed to download backup.')
        });
    }

    openRestoreDialog(row: BackupFileDto): void {
        this.restoreTarget = row;
        this.confirmationPhrase = '';
        this.showRestoreDialog = true;
    }

    closeRestoreDialog(): void {
        this.showRestoreDialog = false;
        this.restoreTarget = null;
        this.confirmationPhrase = '';
    }

    confirmRestore(): void {
        if (!this.restoreTarget || this.confirmationPhrase !== 'RESTORE') return;

        this.confirmSvc.confirm({
            message: `This is your final confirmation. Restoring <strong>${this.restoreTarget.fileName}</strong> will permanently replace all current data. Continue?`,
            header: 'Final Confirmation',
            icon: 'pi pi-exclamation-triangle',
            acceptLabel: 'Yes, Restore Now',
            rejectLabel: 'Cancel',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => this.doRestore()
        });
    }

    private doRestore(): void {
        if (!this.restoreTarget) return;
        this.restoring.set(true);
        this.backupSvc.restore({ fileName: this.restoreTarget.fileName, confirmationPhrase: this.confirmationPhrase }).subscribe({
            next: res => {
                this.restoring.set(false);
                if (res.success) {
                    this.toast.success('Database restored successfully.');
                    this.closeRestoreDialog();
                    this.loadData();
                } else {
                    this.toast.error(res.message || 'Restore failed.');
                }
            },
            error: (err) => { this.restoring.set(false); this.toast.error(err?.error?.message || 'Restore failed.'); }
        });
    }
}
