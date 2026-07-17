// ============================================================
// dashboard.service.ts – HTTP calls to DashboardController (api/dashboard)
// ============================================================
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { API } from '@/app/core/constants/api-endpoints';
import { ApiResponse } from '@/app/core/models/api-response.model';
import { DashboardSummaryDto, BranchComparisonRowDto } from '../models/dashboard.models';

@Injectable({ providedIn: 'root' })
export class DashboardService {
    private http = inject(HttpClient);
    private base = environment.apiBaseUrl;

    getSummary(branchId?: number | null): Observable<ApiResponse<DashboardSummaryDto>> {
        const url = branchId != null
            ? `${this.base}${API.DASHBOARD.SUMMARY}?branchId=${branchId}`
            : `${this.base}${API.DASHBOARD.SUMMARY}`;
        return this.http.get<ApiResponse<DashboardSummaryDto>>(url);
    }

    getBranchComparison(): Observable<ApiResponse<BranchComparisonRowDto[]>> {
        return this.http.get<ApiResponse<BranchComparisonRowDto[]>>(`${this.base}${API.DASHBOARD.BRANCH_COMPARISON}`);
    }
}
