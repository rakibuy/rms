// ============================================================
// menu-item.service.ts – HTTP calls to MenuItemController
// ============================================================
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { API } from '@/app/core/constants/api-endpoints';
import { ApiResponse, PagedResult } from '@/app/core/models/api-response.model';
import { MenuItemDto, CreateMenuItemDto, MenuItemFilterDto } from '../models/menu-item.models';

@Injectable({ providedIn: 'root' })
export class MenuItemService {
    private http = inject(HttpClient);
    private base = environment.apiBaseUrl;

    getById(id: number): Observable<ApiResponse<MenuItemDto>> {
        return this.http.get<ApiResponse<MenuItemDto>>(`${this.base}${API.MENU_ITEMS.BY_ID(id)}`);
    }

    getAll(): Observable<ApiResponse<MenuItemDto[]>> {
        return this.http.get<ApiResponse<MenuItemDto[]>>(`${this.base}${API.MENU_ITEMS.BASE}`);
    }

    getPaged(filter: MenuItemFilterDto): Observable<ApiResponse<PagedResult<MenuItemDto>>> {
        return this.http.post<ApiResponse<PagedResult<MenuItemDto>>>(`${this.base}${API.MENU_ITEMS.PAGED}`, filter);
    }

    create(dto: CreateMenuItemDto): Observable<ApiResponse<MenuItemDto>> {
        return this.http.post<ApiResponse<MenuItemDto>>(`${this.base}${API.MENU_ITEMS.BASE}`, dto);
    }

    update(id: number, dto: CreateMenuItemDto): Observable<ApiResponse<MenuItemDto>> {
        return this.http.put<ApiResponse<MenuItemDto>>(`${this.base}${API.MENU_ITEMS.BY_ID(id)}`, dto);
    }

    delete(id: number): Observable<ApiResponse<boolean>> {
        return this.http.delete<ApiResponse<boolean>>(`${this.base}${API.MENU_ITEMS.BY_ID(id)}`);
    }
}
