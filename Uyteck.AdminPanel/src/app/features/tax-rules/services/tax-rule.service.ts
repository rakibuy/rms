// ============================================================
// tax-rule.service.ts – HTTP calls to TaxRuleController
// ============================================================
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { API } from '@/app/core/constants/api-endpoints';
import { ApiResponse } from '@/app/core/models/api-response.model';
import { TaxRuleDto, CreateTaxRuleDto, ComputeTaxDto, ComputeTaxResultDto } from '../models/tax-rule.models';

@Injectable({ providedIn: 'root' })
export class TaxRuleService {
    private http = inject(HttpClient);
    private base = environment.apiBaseUrl;

    getById(id: number): Observable<ApiResponse<TaxRuleDto>> {
        return this.http.get<ApiResponse<TaxRuleDto>>(`${this.base}${API.TAX_RULES.BY_ID(id)}`);
    }

    getAll(branchId?: number): Observable<ApiResponse<TaxRuleDto[]>> {
        const url = branchId != null
            ? `${this.base}${API.TAX_RULES.BASE}?branchId=${branchId}`
            : `${this.base}${API.TAX_RULES.BASE}`;
        return this.http.get<ApiResponse<TaxRuleDto[]>>(url);
    }

    create(dto: CreateTaxRuleDto): Observable<ApiResponse<TaxRuleDto>> {
        return this.http.post<ApiResponse<TaxRuleDto>>(`${this.base}${API.TAX_RULES.BASE}`, dto);
    }

    update(id: number, dto: CreateTaxRuleDto): Observable<ApiResponse<TaxRuleDto>> {
        return this.http.put<ApiResponse<TaxRuleDto>>(`${this.base}${API.TAX_RULES.BY_ID(id)}`, dto);
    }

    delete(id: number): Observable<ApiResponse<boolean>> {
        return this.http.delete<ApiResponse<boolean>>(`${this.base}${API.TAX_RULES.BY_ID(id)}`);
    }

    compute(dto: ComputeTaxDto): Observable<ApiResponse<ComputeTaxResultDto>> {
        return this.http.post<ApiResponse<ComputeTaxResultDto>>(`${this.base}${API.TAX_RULES.COMPUTE}`, dto);
    }
}
