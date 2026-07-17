// ============================================================
// reservation.service.ts – HTTP calls to ReservationController
// ============================================================
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { API } from '@/app/core/constants/api-endpoints';
import { ApiResponse, PagedResult } from '@/app/core/models/api-response.model';
import {
    ReservationDto, CreateReservationDto, ReservationFilterDto, UpdateReservationStatusDto
} from '../models/reservation.models';

@Injectable({ providedIn: 'root' })
export class ReservationService {
    private http = inject(HttpClient);
    private base = environment.apiBaseUrl;

    getById(id: number): Observable<ApiResponse<ReservationDto>> {
        return this.http.get<ApiResponse<ReservationDto>>(`${this.base}${API.RESERVATIONS.BY_ID(id)}`);
    }

    getAll(): Observable<ApiResponse<ReservationDto[]>> {
        return this.http.get<ApiResponse<ReservationDto[]>>(`${this.base}${API.RESERVATIONS.BASE}`);
    }

    getPaged(filter: ReservationFilterDto): Observable<ApiResponse<PagedResult<ReservationDto>>> {
        return this.http.post<ApiResponse<PagedResult<ReservationDto>>>(`${this.base}${API.RESERVATIONS.PAGED}`, filter);
    }

    create(dto: CreateReservationDto): Observable<ApiResponse<ReservationDto>> {
        return this.http.post<ApiResponse<ReservationDto>>(`${this.base}${API.RESERVATIONS.BASE}`, dto);
    }

    update(id: number, dto: CreateReservationDto): Observable<ApiResponse<ReservationDto>> {
        return this.http.put<ApiResponse<ReservationDto>>(`${this.base}${API.RESERVATIONS.BY_ID(id)}`, dto);
    }

    delete(id: number): Observable<ApiResponse<boolean>> {
        return this.http.delete<ApiResponse<boolean>>(`${this.base}${API.RESERVATIONS.BY_ID(id)}`);
    }

    updateStatus(id: number, dto: UpdateReservationStatusDto): Observable<ApiResponse<ReservationDto>> {
        return this.http.patch<ApiResponse<ReservationDto>>(`${this.base}${API.RESERVATIONS.STATUS(id)}`, dto);
    }
}
