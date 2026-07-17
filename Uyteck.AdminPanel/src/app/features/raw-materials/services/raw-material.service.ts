// ============================================================
// raw-material.service.ts – HTTP calls to RawMaterialController
// ============================================================
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { API } from '@/app/core/constants/api-endpoints';
import { ApiResponse, PagedResult } from '@/app/core/models/api-response.model';
import {
    RawMaterialDto, CreateRawMaterialDto, RawMaterialFilterDto,
    StockAdjustmentDto, ExpiringBatchDto
} from '../models/raw-material.models';

@Injectable({ providedIn: 'root' })
export class RawMaterialService {
    private http = inject(HttpClient);
    private base = environment.apiBaseUrl;

    getById(id: number): Observable<ApiResponse<RawMaterialDto>> {
        return this.http.get<ApiResponse<RawMaterialDto>>(`${this.base}${API.RAW_MATERIALS.BY_ID(id)}`);
    }

    getPaged(filter: RawMaterialFilterDto): Observable<ApiResponse<PagedResult<RawMaterialDto>>> {
        return this.http.post<ApiResponse<PagedResult<RawMaterialDto>>>(`${this.base}${API.RAW_MATERIALS.PAGED}`, filter);
    }

    getLowStock(branchId?: number | null): Observable<ApiResponse<RawMaterialDto[]>> {
        const params = branchId ? `?branchId=${branchId}` : '';
        return this.http.get<ApiResponse<RawMaterialDto[]>>(`${this.base}${API.RAW_MATERIALS.LOW_STOCK}${params}`);
    }

    getExpiring(branchId?: number | null, daysAhead = 7): Observable<ApiResponse<ExpiringBatchDto[]>> {
        const params = `?daysAhead=${daysAhead}` + (branchId ? `&branchId=${branchId}` : '');
        return this.http.get<ApiResponse<ExpiringBatchDto[]>>(`${this.base}${API.RAW_MATERIALS.EXPIRING}${params}`);
    }

    create(dto: CreateRawMaterialDto): Observable<ApiResponse<RawMaterialDto>> {
        return this.http.post<ApiResponse<RawMaterialDto>>(`${this.base}${API.RAW_MATERIALS.BASE}`, dto);
    }

    update(id: number, dto: CreateRawMaterialDto): Observable<ApiResponse<RawMaterialDto>> {
        return this.http.put<ApiResponse<RawMaterialDto>>(`${this.base}${API.RAW_MATERIALS.BY_ID(id)}`, dto);
    }

    adjustStock(id: number, dto: StockAdjustmentDto): Observable<ApiResponse<RawMaterialDto>> {
        return this.http.post<ApiResponse<RawMaterialDto>>(`${this.base}${API.RAW_MATERIALS.ADJUST_STOCK(id)}`, dto);
    }

    delete(id: number): Observable<ApiResponse<boolean>> {
        return this.http.delete<ApiResponse<boolean>>(`${this.base}${API.RAW_MATERIALS.BY_ID(id)}`);
    }
}
