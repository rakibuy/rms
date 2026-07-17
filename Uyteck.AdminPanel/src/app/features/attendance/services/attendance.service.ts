// ============================================================
// attendance.service.ts – HTTP calls to AttendanceController
// ============================================================
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { API } from '@/app/core/constants/api-endpoints';
import { ApiResponse, PagedResult } from '@/app/core/models/api-response.model';
import { AttendanceDto, AttendanceFilterDto, ManualAttendanceDto } from '../models/attendance.models';

@Injectable({ providedIn: 'root' })
export class AttendanceService {
    private http = inject(HttpClient);
    private base = environment.apiBaseUrl;

    checkIn(employeeProfileId: number): Observable<ApiResponse<AttendanceDto>> {
        return this.http.post<ApiResponse<AttendanceDto>>(`${this.base}${API.ATTENDANCE.CHECK_IN(employeeProfileId)}`, {});
    }

    checkOut(employeeProfileId: number): Observable<ApiResponse<AttendanceDto>> {
        return this.http.post<ApiResponse<AttendanceDto>>(`${this.base}${API.ATTENDANCE.CHECK_OUT(employeeProfileId)}`, {});
    }

    getByEmployee(employeeProfileId: number, startDate?: string, endDate?: string): Observable<ApiResponse<AttendanceDto[]>> {
        let params: Record<string, string> = {};
        if (startDate) params['startDate'] = startDate;
        if (endDate) params['endDate'] = endDate;
        return this.http.get<ApiResponse<AttendanceDto[]>>(`${this.base}${API.ATTENDANCE.BY_EMPLOYEE(employeeProfileId)}`, { params });
    }

    getPaged(filter: AttendanceFilterDto): Observable<ApiResponse<PagedResult<AttendanceDto>>> {
        return this.http.post<ApiResponse<PagedResult<AttendanceDto>>>(`${this.base}${API.ATTENDANCE.PAGED}`, filter);
    }

    markManual(dto: ManualAttendanceDto): Observable<ApiResponse<AttendanceDto>> {
        return this.http.post<ApiResponse<AttendanceDto>>(`${this.base}${API.ATTENDANCE.MANUAL}`, dto);
    }
}
