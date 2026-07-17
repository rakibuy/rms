// ============================================================
// shift.service.ts – HTTP calls to ShiftController
// ============================================================
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { API } from '@/app/core/constants/api-endpoints';
import { ApiResponse } from '@/app/core/models/api-response.model';
import {
    ShiftDto, CreateShiftDto,
    ShiftAssignmentDto, CreateShiftAssignmentDto, ShiftAssignmentFilterDto
} from '../models/shift.models';

@Injectable({ providedIn: 'root' })
export class ShiftService {
    private http = inject(HttpClient);
    private base = environment.apiBaseUrl;

    getById(id: number): Observable<ApiResponse<ShiftDto>> {
        return this.http.get<ApiResponse<ShiftDto>>(`${this.base}${API.SHIFTS.BY_ID(id)}`);
    }

    getAll(): Observable<ApiResponse<ShiftDto[]>> {
        return this.http.get<ApiResponse<ShiftDto[]>>(`${this.base}${API.SHIFTS.BASE}`);
    }

    create(dto: CreateShiftDto): Observable<ApiResponse<ShiftDto>> {
        return this.http.post<ApiResponse<ShiftDto>>(`${this.base}${API.SHIFTS.BASE}`, dto);
    }

    update(id: number, dto: CreateShiftDto): Observable<ApiResponse<ShiftDto>> {
        return this.http.put<ApiResponse<ShiftDto>>(`${this.base}${API.SHIFTS.BY_ID(id)}`, dto);
    }

    delete(id: number): Observable<ApiResponse<boolean>> {
        return this.http.delete<ApiResponse<boolean>>(`${this.base}${API.SHIFTS.BY_ID(id)}`);
    }

    // ── Shift assignments ────────────────────────────────────────────────

    assign(dto: CreateShiftAssignmentDto): Observable<ApiResponse<ShiftAssignmentDto>> {
        return this.http.post<ApiResponse<ShiftAssignmentDto>>(`${this.base}${API.SHIFTS.ASSIGNMENTS}`, dto);
    }

    getAssignments(filter: ShiftAssignmentFilterDto): Observable<ApiResponse<ShiftAssignmentDto[]>> {
        let params: Record<string, string> = {};
        if (filter.employeeProfileId != null) params['EmployeeProfileId'] = String(filter.employeeProfileId);
        if (filter.shiftId != null) params['ShiftId'] = String(filter.shiftId);
        if (filter.startDate) params['StartDate'] = filter.startDate;
        if (filter.endDate) params['EndDate'] = filter.endDate;
        return this.http.get<ApiResponse<ShiftAssignmentDto[]>>(`${this.base}${API.SHIFTS.ASSIGNMENTS}`, { params });
    }

    removeAssignment(id: number): Observable<ApiResponse<boolean>> {
        return this.http.delete<ApiResponse<boolean>>(`${this.base}${API.SHIFTS.ASSIGNMENT_BY_ID(id)}`);
    }
}
