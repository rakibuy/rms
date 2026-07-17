// ============================================================
// delivery.service.ts – HTTP calls to DeliveryController
// ============================================================
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { API } from '@/app/core/constants/api-endpoints';
import { ApiResponse, PagedResult } from '@/app/core/models/api-response.model';
import {
    DeliveryDto, DeliveryFilterDto, AssignDeliveryDto,
    UpdateDeliveryLocationDto, MarkDeliveredDto, MarkFailedDto
} from '../models/delivery.models';

@Injectable({ providedIn: 'root' })
export class DeliveryService {
    private http = inject(HttpClient);
    private base = environment.apiBaseUrl;

    getById(id: number): Observable<ApiResponse<DeliveryDto>> {
        return this.http.get<ApiResponse<DeliveryDto>>(`${this.base}${API.DELIVERIES.BY_ID(id)}`);
    }

    getPaged(filter: DeliveryFilterDto): Observable<ApiResponse<PagedResult<DeliveryDto>>> {
        return this.http.post<ApiResponse<PagedResult<DeliveryDto>>>(`${this.base}${API.DELIVERIES.PAGED}`, filter);
    }

    assign(id: number, dto: AssignDeliveryDto): Observable<ApiResponse<DeliveryDto>> {
        return this.http.post<ApiResponse<DeliveryDto>>(`${this.base}${API.DELIVERIES.ASSIGN(id)}`, dto);
    }

    markPickedUp(id: number): Observable<ApiResponse<DeliveryDto>> {
        return this.http.post<ApiResponse<DeliveryDto>>(`${this.base}${API.DELIVERIES.PICKUP(id)}`, {});
    }

    markOnTheWay(id: number): Observable<ApiResponse<DeliveryDto>> {
        return this.http.post<ApiResponse<DeliveryDto>>(`${this.base}${API.DELIVERIES.ON_THE_WAY(id)}`, {});
    }

    updateLocation(id: number, dto: UpdateDeliveryLocationDto): Observable<ApiResponse<DeliveryDto>> {
        return this.http.post<ApiResponse<DeliveryDto>>(`${this.base}${API.DELIVERIES.LOCATION(id)}`, dto);
    }

    markDelivered(id: number, dto: MarkDeliveredDto): Observable<ApiResponse<DeliveryDto>> {
        return this.http.post<ApiResponse<DeliveryDto>>(`${this.base}${API.DELIVERIES.DELIVER(id)}`, dto);
    }

    markFailed(id: number, dto: MarkFailedDto): Observable<ApiResponse<DeliveryDto>> {
        return this.http.post<ApiResponse<DeliveryDto>>(`${this.base}${API.DELIVERIES.FAIL(id)}`, dto);
    }
}
