// ============================================================
// delivery-staff.service.ts – HTTP calls to DeliveryPersonController
// ============================================================
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { API } from '@/app/core/constants/api-endpoints';
import { ApiResponse, PagedResult } from '@/app/core/models/api-response.model';
import { DeliveryPersonDto, CreateDeliveryPersonDto, DeliveryPersonFilterDto } from '../models/delivery-staff.models';

@Injectable({ providedIn: 'root' })
export class DeliveryStaffService {
    private http = inject(HttpClient);
    private base = environment.apiBaseUrl;

    getById(id: number): Observable<ApiResponse<DeliveryPersonDto>> {
        return this.http.get<ApiResponse<DeliveryPersonDto>>(`${this.base}${API.DELIVERY_STAFF.BY_ID(id)}`);
    }

    getPaged(filter: DeliveryPersonFilterDto): Observable<ApiResponse<PagedResult<DeliveryPersonDto>>> {
        return this.http.post<ApiResponse<PagedResult<DeliveryPersonDto>>>(`${this.base}${API.DELIVERY_STAFF.PAGED}`, filter);
    }

    getAvailable(branchId: number): Observable<ApiResponse<DeliveryPersonDto[]>> {
        return this.http.get<ApiResponse<DeliveryPersonDto[]>>(`${this.base}${API.DELIVERY_STAFF.AVAILABLE(branchId)}`);
    }

    create(dto: CreateDeliveryPersonDto): Observable<ApiResponse<DeliveryPersonDto>> {
        return this.http.post<ApiResponse<DeliveryPersonDto>>(`${this.base}${API.DELIVERY_STAFF.BASE}`, dto);
    }

    update(id: number, dto: CreateDeliveryPersonDto): Observable<ApiResponse<DeliveryPersonDto>> {
        return this.http.put<ApiResponse<DeliveryPersonDto>>(`${this.base}${API.DELIVERY_STAFF.BY_ID(id)}`, dto);
    }

    delete(id: number): Observable<ApiResponse<boolean>> {
        return this.http.delete<ApiResponse<boolean>>(`${this.base}${API.DELIVERY_STAFF.BY_ID(id)}`);
    }
}
