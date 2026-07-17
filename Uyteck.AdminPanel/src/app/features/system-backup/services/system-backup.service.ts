// ============================================================
// system-backup.service.ts – HTTP calls to BackupController
// ============================================================
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { API } from '@/app/core/constants/api-endpoints';
import { ApiResponse } from '@/app/core/models/api-response.model';
import { BackupFileDto, CreateBackupResultDto, RestoreBackupDto, RestoreBackupResultDto } from '../models/system-backup.models';

@Injectable({ providedIn: 'root' })
export class SystemBackupService {
    private http = inject(HttpClient);
    private base = environment.apiBaseUrl;

    createBackup(): Observable<ApiResponse<CreateBackupResultDto>> {
        return this.http.post<ApiResponse<CreateBackupResultDto>>(`${this.base}${API.SYSTEM_BACKUP.CREATE}`, {});
    }

    listBackups(): Observable<ApiResponse<BackupFileDto[]>> {
        return this.http.get<ApiResponse<BackupFileDto[]>>(`${this.base}${API.SYSTEM_BACKUP.LIST}`);
    }

    downloadBackup(fileName: string): Observable<Blob> {
        return this.http.get(`${this.base}${API.SYSTEM_BACKUP.DOWNLOAD(fileName)}`, { responseType: 'blob' });
    }

    restore(dto: RestoreBackupDto): Observable<ApiResponse<RestoreBackupResultDto>> {
        return this.http.post<ApiResponse<RestoreBackupResultDto>>(`${this.base}${API.SYSTEM_BACKUP.RESTORE}`, dto);
    }
}
