// ============================================================
// role-permission.service.ts – HTTP calls to RoleMenuPermissionController
// ============================================================
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { API } from '@/app/core/constants/api-endpoints';
import { ApiResponse } from '@/app/core/models/api-response.model';
import {
    RolePermissionsGridDto,
    SaveRolePermissionsDto
} from '../models/role-permission.models';

@Injectable({ providedIn: 'root' })
export class RolePermissionService {
    private http = inject(HttpClient);
    private base = environment.apiBaseUrl;

    getGridByRole(roleId: number): Observable<ApiResponse<RolePermissionsGridDto>> {
        return this.http.get<ApiResponse<RolePermissionsGridDto>>(
            `${this.base}${API.ROLE_PERMISSIONS.GRID(roleId)}`
        );
    }

    savePermissions(dto: SaveRolePermissionsDto): Observable<ApiResponse<boolean>> {
        return this.http.post<ApiResponse<boolean>>(
            `${this.base}${API.ROLE_PERMISSIONS.SAVE}`, dto
        );
    }
}
