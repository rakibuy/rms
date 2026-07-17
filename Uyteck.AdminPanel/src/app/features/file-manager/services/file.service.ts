import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { ApiResponse } from '@/app/core/models/api-response.model';
import { FileInfoDto, FileUploadResult } from '../models/file.models';

@Injectable({ providedIn: 'root' })
export class FileManagerService {
    private http = inject(HttpClient);
    private base = `${environment.apiBaseUrl}/file`;

    upload(file: File, folder = 'general'): Observable<ApiResponse<FileUploadResult>> {
        const form = new FormData();
        form.append('file', file);
        return this.http.post<ApiResponse<FileUploadResult>>(`${this.base}/upload?folder=${folder}`, form);
    }

    list(folder?: string): Observable<ApiResponse<FileInfoDto[]>> {
        const params = folder ? new HttpParams().set('folder', folder) : undefined;
        return this.http.get<ApiResponse<FileInfoDto[]>>(this.base, { params });
    }

    delete(folder: string, fileName: string): Observable<ApiResponse<boolean>> {
        const params = new HttpParams().set('folder', folder).set('fileName', fileName);
        return this.http.delete<ApiResponse<boolean>>(this.base, { params });
    }
}
