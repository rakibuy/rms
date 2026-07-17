import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { API } from '@/app/core/constants/api-endpoints';
import { ApiResponse } from '@/app/core/models/api-response.model';
import { MenuCategoryDto, CreateMenuCategoryDto, UpdateMenuCategoryDto } from '../models/menu.models';

@Injectable({ providedIn: 'root' })
export class MenuCategoryService {
    private http = inject(HttpClient);
    private base = environment.apiBaseUrl;

    getAll(): Observable<ApiResponse<MenuCategoryDto[]>> {
        return this.http.get<ApiResponse<MenuCategoryDto[]>>(`${this.base}${API.MENU_CATEGORIES.BASE}`);
    }

    getById(id: number): Observable<ApiResponse<MenuCategoryDto>> {
        return this.http.get<ApiResponse<MenuCategoryDto>>(`${this.base}${API.MENU_CATEGORIES.BY_ID(id)}`);
    }

    create(dto: CreateMenuCategoryDto): Observable<ApiResponse<MenuCategoryDto>> {
        return this.http.post<ApiResponse<MenuCategoryDto>>(`${this.base}${API.MENU_CATEGORIES.BASE}`, dto);
    }

    update(id: number, dto: UpdateMenuCategoryDto): Observable<ApiResponse<MenuCategoryDto>> {
        return this.http.put<ApiResponse<MenuCategoryDto>>(`${this.base}${API.MENU_CATEGORIES.BY_ID(id)}`, dto);
    }

    delete(id: number): Observable<ApiResponse<boolean>> {
        return this.http.delete<ApiResponse<boolean>>(`${this.base}${API.MENU_CATEGORIES.BY_ID(id)}`);
    }
}
