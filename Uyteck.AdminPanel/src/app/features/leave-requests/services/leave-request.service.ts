// ============================================================
// leave-request.service.ts – HTTP calls to LeaveRequestController
// ============================================================
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { API } from '@/app/core/constants/api-endpoints';
import { ApiResponse, PagedResult } from '@/app/core/models/api-response.model';
import { LeaveRequestDto, CreateLeaveRequestDto, LeaveRequestFilterDto } from '../models/leave-request.models';

@Injectable({ providedIn: 'root' })
export class LeaveRequestService {
    private http = inject(HttpClient);
    private base = environment.apiBaseUrl;

    getById(id: number): Observable<ApiResponse<LeaveRequestDto>> {
        return this.http.get<ApiResponse<LeaveRequestDto>>(`${this.base}${API.LEAVE_REQUESTS.BY_ID(id)}`);
    }

    getPaged(filter: LeaveRequestFilterDto): Observable<ApiResponse<PagedResult<LeaveRequestDto>>> {
        return this.http.post<ApiResponse<PagedResult<LeaveRequestDto>>>(`${this.base}${API.LEAVE_REQUESTS.PAGED}`, filter);
    }

    create(dto: CreateLeaveRequestDto): Observable<ApiResponse<LeaveRequestDto>> {
        return this.http.post<ApiResponse<LeaveRequestDto>>(`${this.base}${API.LEAVE_REQUESTS.BASE}`, dto);
    }

    approve(id: number): Observable<ApiResponse<LeaveRequestDto>> {
        return this.http.post<ApiResponse<LeaveRequestDto>>(`${this.base}${API.LEAVE_REQUESTS.APPROVE(id)}`, {});
    }

    reject(id: number): Observable<ApiResponse<LeaveRequestDto>> {
        return this.http.post<ApiResponse<LeaveRequestDto>>(`${this.base}${API.LEAVE_REQUESTS.REJECT(id)}`, {});
    }

    cancel(id: number): Observable<ApiResponse<boolean>> {
        return this.http.delete<ApiResponse<boolean>>(`${this.base}${API.LEAVE_REQUESTS.BY_ID(id)}`);
    }
}
