// ============================================================
// system-backup.models.ts – mirrors backend Backup DTOs
// ============================================================

export interface BackupFileDto {
    fileName: string;
    sizeBytes: number;
    createdAt: string;
    backupMethod: string;
}

export interface CreateBackupResultDto {
    success: boolean;
    fileName: string | null;
    sizeBytes: number;
    backupMethod: string;
    message: string | null;
}

export interface RestoreBackupDto {
    fileName: string;
    confirmationPhrase: string;
}

export interface RestoreBackupResultDto {
    success: boolean;
    message: string | null;
}
