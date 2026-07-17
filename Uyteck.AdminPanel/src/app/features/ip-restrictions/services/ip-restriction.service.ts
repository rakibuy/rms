// ============================================================
// ip-restriction.service.ts – HTTP calls to IpRestrictionRuleController
// ============================================================
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { API } from '@/app/core/constants/api-endpoints';
import { ApiResponse, PagedResult } from '@/app/core/models/api-response.model';
import { IpRestrictionRuleDto, CreateIpRestrictionRuleDto, IpRestrictionRuleFilterDto } from '../models/ip-restriction.models';

@Injectable({ providedIn: 'root' })
export class IpRestrictionService {
    private http = inject(HttpClient);
    private base = environment.apiBaseUrl;

    getById(id: number): Observable<ApiResponse<IpRestrictionRuleDto>> {
        return this.http.get<ApiResponse<IpRestrictionRuleDto>>(`${this.base}${API.IP_RESTRICTIONS.BY_ID(id)}`);
    }

    getPaged(filter: IpRestrictionRuleFilterDto): Observable<ApiResponse<PagedResult<IpRestrictionRuleDto>>> {
        return this.http.post<ApiResponse<PagedResult<IpRestrictionRuleDto>>>(`${this.base}${API.IP_RESTRICTIONS.PAGED}`, filter);
    }

    create(dto: CreateIpRestrictionRuleDto): Observable<ApiResponse<IpRestrictionRuleDto>> {
        return this.http.post<ApiResponse<IpRestrictionRuleDto>>(`${this.base}${API.IP_RESTRICTIONS.BASE}`, dto);
    }

    update(id: number, dto: CreateIpRestrictionRuleDto): Observable<ApiResponse<IpRestrictionRuleDto>> {
        return this.http.put<ApiResponse<IpRestrictionRuleDto>>(`${this.base}${API.IP_RESTRICTIONS.BY_ID(id)}`, dto);
    }

    delete(id: number): Observable<ApiResponse<boolean>> {
        return this.http.delete<ApiResponse<boolean>>(`${this.base}${API.IP_RESTRICTIONS.BY_ID(id)}`);
    }
}
