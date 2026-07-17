// ============================================================
// menu-category.service.ts – HTTP calls to MenuItemCategoryController
// ============================================================
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { API } from '@/app/core/constants/api-endpoints';
import { ApiResponse, PagedResult } from '@/app/core/models/api-response.model';
import { MenuCategoryDto, CreateMenuCategoryDto, MenuCategoryFilterDto } from '../models/menu-category.models';

@Injectable({ providedIn: 'root' })
export class MenuCategoryService {
    private http = inject(HttpClient);
    private base = environment.apiBaseUrl;

    getById(id: number): Observable<ApiResponse<MenuCategoryDto>> {
        return this.http.get<ApiResponse<MenuCategoryDto>>(`${this.base}${API.MENU_ITEM_CATEGORIES.BY_ID(id)}`);
    }

    getAll(): Observable<ApiResponse<MenuCategoryDto[]>> {
        return this.http.get<ApiResponse<MenuCategoryDto[]>>(`${this.base}${API.MENU_ITEM_CATEGORIES.BASE}`);
    }

    getPaged(filter: MenuCategoryFilterDto): Observable<ApiResponse<PagedResult<MenuCategoryDto>>> {
        return this.http.post<ApiResponse<PagedResult<MenuCategoryDto>>>(`${this.base}${API.MENU_ITEM_CATEGORIES.PAGED}`, filter);
    }

    create(dto: CreateMenuCategoryDto): Observable<ApiResponse<MenuCategoryDto>> {
        return this.http.post<ApiResponse<MenuCategoryDto>>(`${this.base}${API.MENU_ITEM_CATEGORIES.BASE}`, dto);
    }

    update(id: number, dto: CreateMenuCategoryDto): Observable<ApiResponse<MenuCategoryDto>> {
        return this.http.put<ApiResponse<MenuCategoryDto>>(`${this.base}${API.MENU_ITEM_CATEGORIES.BY_ID(id)}`, dto);
    }

    delete(id: number): Observable<ApiResponse<boolean>> {
        return this.http.delete<ApiResponse<boolean>>(`${this.base}${API.MENU_ITEM_CATEGORIES.BY_ID(id)}`);
    }
}
