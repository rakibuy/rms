// ============================================================
// print-job.service.ts – HTTP calls to PrintJobController (read-only audit view)
// ============================================================
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { API } from '@/app/core/constants/api-endpoints';
import { ApiResponse, PagedResult } from '@/app/core/models/api-response.model';
import { PrintJobDto, PrintJobFilterDto } from '../models/print-job.models';

@Injectable({ providedIn: 'root' })
export class PrintJobService {
    private http = inject(HttpClient);
    private base = environment.apiBaseUrl;

    getPaged(filter: PrintJobFilterDto): Observable<ApiResponse<PagedResult<PrintJobDto>>> {
        return this.http.post<ApiResponse<PagedResult<PrintJobDto>>>(`${this.base}${API.PRINT_JOBS.PAGED}`, filter);
    }
}
