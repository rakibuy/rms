// ============================================================
// addon.service.ts – HTTP calls to AddonController
// ============================================================
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { API } from '@/app/core/constants/api-endpoints';
import { ApiResponse, PagedResult } from '@/app/core/models/api-response.model';
import { AddonDto, CreateAddonDto, AddonFilterDto } from '../models/addon.models';

@Injectable({ providedIn: 'root' })
export class AddonService {
    private http = inject(HttpClient);
    private base = environment.apiBaseUrl;

    getById(id: number): Observable<ApiResponse<AddonDto>> {
        return this.http.get<ApiResponse<AddonDto>>(`${this.base}${API.ADDONS.BY_ID(id)}`);
    }

    getAll(): Observable<ApiResponse<AddonDto[]>> {
        return this.http.get<ApiResponse<AddonDto[]>>(`${this.base}${API.ADDONS.BASE}`);
    }

    getPaged(filter: AddonFilterDto): Observable<ApiResponse<PagedResult<AddonDto>>> {
        return this.http.post<ApiResponse<PagedResult<AddonDto>>>(`${this.base}${API.ADDONS.PAGED}`, filter);
    }

    create(dto: CreateAddonDto): Observable<ApiResponse<AddonDto>> {
        return this.http.post<ApiResponse<AddonDto>>(`${this.base}${API.ADDONS.BASE}`, dto);
    }

    update(id: number, dto: CreateAddonDto): Observable<ApiResponse<AddonDto>> {
        return this.http.put<ApiResponse<AddonDto>>(`${this.base}${API.ADDONS.BY_ID(id)}`, dto);
    }

    delete(id: number): Observable<ApiResponse<boolean>> {
        return this.http.delete<ApiResponse<boolean>>(`${this.base}${API.ADDONS.BY_ID(id)}`);
    }
}
