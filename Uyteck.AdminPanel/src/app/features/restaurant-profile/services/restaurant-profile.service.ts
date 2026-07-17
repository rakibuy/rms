// ============================================================
// restaurant-profile.service.ts
// Reuses the existing generic AppSetting endpoints
// (POST /appsetting/list, POST /appsetting) scoped to
// Category = "Restaurant". Mirrors the HTTP calls used in
// features/administration/app-settings/app-settings.component.ts
// (that component isn't a standalone injectable service, so
// the calls are re-declared here rather than duplicating a service).
// ============================================================
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { API } from '@/app/core/constants/api-endpoints';
import { ApiResponse, PagedResult } from '@/app/core/models/api-response.model';
import { AppSettingDto, AppSettingFilterDto, UpsertAppSettingDto } from '../models/restaurant-profile.models';

export const RESTAURANT_CATEGORY = 'Restaurant';

@Injectable({ providedIn: 'root' })
export class RestaurantProfileService {
    private http = inject(HttpClient);
    private base = environment.apiBaseUrl;

    getList(filter: AppSettingFilterDto): Observable<ApiResponse<PagedResult<AppSettingDto>>> {
        return this.http.post<ApiResponse<PagedResult<AppSettingDto>>>(`${this.base}${API.APP_SETTINGS.LIST}`, filter);
    }

    upsert(dto: UpsertAppSettingDto): Observable<ApiResponse<AppSettingDto>> {
        return this.http.post<ApiResponse<AppSettingDto>>(`${this.base}${API.APP_SETTINGS.UPSERT}`, dto);
    }
}
