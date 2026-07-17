// ============================================================
// employee.service.ts – HTTP calls to EmployeeProfileController
// ============================================================
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { API } from '@/app/core/constants/api-endpoints';
import { ApiResponse, PagedResult } from '@/app/core/models/api-response.model';
import { EmployeeProfileDto, CreateEmployeeProfileDto, UpdateEmployeeProfileDto, EmployeeProfileFilterDto } from '../models/employee.models';

@Injectable({ providedIn: 'root' })
export class EmployeeService {
    private http = inject(HttpClient);
    private base = environment.apiBaseUrl;

    getById(id: number): Observable<ApiResponse<EmployeeProfileDto>> {
        return this.http.get<ApiResponse<EmployeeProfileDto>>(`${this.base}${API.EMPLOYEES.BY_ID(id)}`);
    }

    getPaged(filter: EmployeeProfileFilterDto): Observable<ApiResponse<PagedResult<EmployeeProfileDto>>> {
        return this.http.post<ApiResponse<PagedResult<EmployeeProfileDto>>>(`${this.base}${API.EMPLOYEES.PAGED}`, filter);
    }

    create(dto: CreateEmployeeProfileDto): Observable<ApiResponse<EmployeeProfileDto>> {
        return this.http.post<ApiResponse<EmployeeProfileDto>>(`${this.base}${API.EMPLOYEES.BASE}`, dto);
    }

    update(id: number, dto: UpdateEmployeeProfileDto): Observable<ApiResponse<EmployeeProfileDto>> {
        return this.http.put<ApiResponse<EmployeeProfileDto>>(`${this.base}${API.EMPLOYEES.BY_ID(id)}`, dto);
    }

    delete(id: number): Observable<ApiResponse<boolean>> {
        return this.http.delete<ApiResponse<boolean>>(`${this.base}${API.EMPLOYEES.BY_ID(id)}`);
    }
}
