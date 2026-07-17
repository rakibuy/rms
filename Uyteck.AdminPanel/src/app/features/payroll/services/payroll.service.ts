// ============================================================
// payroll.service.ts – HTTP calls to PayrollController
// ============================================================
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { API } from '@/app/core/constants/api-endpoints';
import { ApiResponse, PagedResult } from '@/app/core/models/api-response.model';
import {
    PayrollDto, GeneratePayrollDto, GeneratePayrollResultDto, PayrollFilterDto, AdjustPayrollDto
} from '../models/payroll.models';

@Injectable({ providedIn: 'root' })
export class PayrollService {
    private http = inject(HttpClient);
    private base = environment.apiBaseUrl;

    getById(id: number): Observable<ApiResponse<PayrollDto>> {
        return this.http.get<ApiResponse<PayrollDto>>(`${this.base}${API.PAYROLL.BY_ID(id)}`);
    }

    getPaged(filter: PayrollFilterDto): Observable<ApiResponse<PagedResult<PayrollDto>>> {
        return this.http.post<ApiResponse<PagedResult<PayrollDto>>>(`${this.base}${API.PAYROLL.PAGED}`, filter);
    }

    generate(dto: GeneratePayrollDto): Observable<ApiResponse<GeneratePayrollResultDto>> {
        return this.http.post<ApiResponse<GeneratePayrollResultDto>>(`${this.base}${API.PAYROLL.GENERATE}`, dto);
    }

    approve(id: number): Observable<ApiResponse<PayrollDto>> {
        return this.http.post<ApiResponse<PayrollDto>>(`${this.base}${API.PAYROLL.APPROVE(id)}`, {});
    }

    markPaid(id: number): Observable<ApiResponse<PayrollDto>> {
        return this.http.post<ApiResponse<PayrollDto>>(`${this.base}${API.PAYROLL.MARK_PAID(id)}`, {});
    }

    adjust(id: number, dto: AdjustPayrollDto): Observable<ApiResponse<PayrollDto>> {
        return this.http.put<ApiResponse<PayrollDto>>(`${this.base}${API.PAYROLL.ADJUST(id)}`, dto);
    }
}
