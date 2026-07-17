// ============================================================
// membership-level.service.ts – HTTP calls to MembershipLevelController
// ============================================================
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { API } from '@/app/core/constants/api-endpoints';
import { ApiResponse } from '@/app/core/models/api-response.model';
import { MembershipLevelDto, CreateMembershipLevelDto } from '../models/membership-level.models';

@Injectable({ providedIn: 'root' })
export class MembershipLevelService {
    private http = inject(HttpClient);
    private base = environment.apiBaseUrl;

    getById(id: number): Observable<ApiResponse<MembershipLevelDto>> {
        return this.http.get<ApiResponse<MembershipLevelDto>>(`${this.base}${API.MEMBERSHIP_LEVELS.BY_ID(id)}`);
    }

    getAll(): Observable<ApiResponse<MembershipLevelDto[]>> {
        return this.http.get<ApiResponse<MembershipLevelDto[]>>(`${this.base}${API.MEMBERSHIP_LEVELS.BASE}`);
    }

    create(dto: CreateMembershipLevelDto): Observable<ApiResponse<MembershipLevelDto>> {
        return this.http.post<ApiResponse<MembershipLevelDto>>(`${this.base}${API.MEMBERSHIP_LEVELS.BASE}`, dto);
    }

    update(id: number, dto: CreateMembershipLevelDto): Observable<ApiResponse<MembershipLevelDto>> {
        return this.http.put<ApiResponse<MembershipLevelDto>>(`${this.base}${API.MEMBERSHIP_LEVELS.BY_ID(id)}`, dto);
    }

    delete(id: number): Observable<ApiResponse<boolean>> {
        return this.http.delete<ApiResponse<boolean>>(`${this.base}${API.MEMBERSHIP_LEVELS.BY_ID(id)}`);
    }
}
