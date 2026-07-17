// ============================================================
// role.service.ts – HTTP calls to RoleController
// ============================================================
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { API } from '@/app/core/constants/api-endpoints';
import { ApiResponse } from '@/app/core/models/api-response.model';
import { RoleDto, CreateRoleDto, UpdateRoleDto } from '../models/role.models';

@Injectable({ providedIn: 'root' })
export class RoleService {
    private http = inject(HttpClient);
    private base = environment.apiBaseUrl;

    getAll(): Observable<ApiResponse<RoleDto[]>> {
        return this.http.get<ApiResponse<RoleDto[]>>(`${this.base}${API.ROLES.BASE}`);
    }

    getById(id: number): Observable<ApiResponse<RoleDto>> {
        return this.http.get<ApiResponse<RoleDto>>(`${this.base}${API.ROLES.BY_ID(id)}`);
    }

    getHierarchy(): Observable<ApiResponse<RoleDto[]>> {
        return this.http.get<ApiResponse<RoleDto[]>>(`${this.base}${API.ROLES.HIERARCHY}`);
    }

    create(dto: CreateRoleDto): Observable<ApiResponse<RoleDto>> {
        return this.http.post<ApiResponse<RoleDto>>(`${this.base}${API.ROLES.BASE}`, dto);
    }

    update(id: number, dto: UpdateRoleDto): Observable<ApiResponse<RoleDto>> {
        return this.http.put<ApiResponse<RoleDto>>(`${this.base}${API.ROLES.BY_ID(id)}`, dto);
    }

    delete(id: number): Observable<ApiResponse<boolean>> {
        return this.http.delete<ApiResponse<boolean>>(`${this.base}${API.ROLES.BY_ID(id)}`);
    }
}
