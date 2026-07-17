// ============================================================
// supplier.service.ts – HTTP calls to SupplierController
// ============================================================
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { API } from '@/app/core/constants/api-endpoints';
import { ApiResponse, PagedResult } from '@/app/core/models/api-response.model';
import {
    SupplierDto, CreateSupplierDto, SupplierFilterDto,
    SupplierDueDto, SupplierPurchaseHistoryItemDto
} from '../models/supplier.models';

@Injectable({ providedIn: 'root' })
export class SupplierService {
    private http = inject(HttpClient);
    private base = environment.apiBaseUrl;

    getById(id: number): Observable<ApiResponse<SupplierDto>> {
        return this.http.get<ApiResponse<SupplierDto>>(`${this.base}${API.SUPPLIERS.BY_ID(id)}`);
    }

    getPaged(filter: SupplierFilterDto): Observable<ApiResponse<PagedResult<SupplierDto>>> {
        return this.http.post<ApiResponse<PagedResult<SupplierDto>>>(`${this.base}${API.SUPPLIERS.PAGED}`, filter);
    }

    getDue(id: number): Observable<ApiResponse<SupplierDueDto>> {
        return this.http.get<ApiResponse<SupplierDueDto>>(`${this.base}${API.SUPPLIERS.DUE(id)}`);
    }

    getPurchaseHistory(id: number): Observable<ApiResponse<SupplierPurchaseHistoryItemDto[]>> {
        return this.http.get<ApiResponse<SupplierPurchaseHistoryItemDto[]>>(`${this.base}${API.SUPPLIERS.PURCHASE_HISTORY(id)}`);
    }

    create(dto: CreateSupplierDto): Observable<ApiResponse<SupplierDto>> {
        return this.http.post<ApiResponse<SupplierDto>>(`${this.base}${API.SUPPLIERS.BASE}`, dto);
    }

    update(id: number, dto: CreateSupplierDto): Observable<ApiResponse<SupplierDto>> {
        return this.http.put<ApiResponse<SupplierDto>>(`${this.base}${API.SUPPLIERS.BY_ID(id)}`, dto);
    }

    delete(id: number): Observable<ApiResponse<boolean>> {
        return this.http.delete<ApiResponse<boolean>>(`${this.base}${API.SUPPLIERS.BY_ID(id)}`);
    }
}
