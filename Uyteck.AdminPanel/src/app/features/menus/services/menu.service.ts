// ============================================================
// menu.service.ts – HTTP calls to MenuController
// ============================================================
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { API } from '@/app/core/constants/api-endpoints';
import { ApiResponse } from '@/app/core/models/api-response.model';
import { MenuDto, CreateMenuDto, UpdateMenuDto } from '../models/menu.models';

@Injectable({ providedIn: 'root' })
export class MenuService {
    private http = inject(HttpClient);
    private base = environment.apiBaseUrl;

    getAll(): Observable<ApiResponse<MenuDto[]>> {
        return this.http.get<ApiResponse<MenuDto[]>>(`${this.base}${API.MENUS.BASE}`);
    }

    getById(id: number): Observable<ApiResponse<MenuDto>> {
        return this.http.get<ApiResponse<MenuDto>>(`${this.base}${API.MENUS.BY_ID(id)}`);
    }

    getHierarchy(): Observable<ApiResponse<MenuDto[]>> {
        return this.http.get<ApiResponse<MenuDto[]>>(`${this.base}${API.MENUS.HIERARCHY}`);
    }

    getUserMenus(): Observable<ApiResponse<MenuDto[]>> {
        return this.http.get<ApiResponse<MenuDto[]>>(`${this.base}${API.MENUS.USER_MENUS}`);
    }

    create(dto: CreateMenuDto): Observable<ApiResponse<MenuDto>> {
        return this.http.post<ApiResponse<MenuDto>>(`${this.base}${API.MENUS.BASE}`, dto);
    }

    update(id: number, dto: UpdateMenuDto): Observable<ApiResponse<MenuDto>> {
        return this.http.put<ApiResponse<MenuDto>>(`${this.base}${API.MENUS.BY_ID(id)}`, dto);
    }

    delete(id: number): Observable<ApiResponse<boolean>> {
        return this.http.delete<ApiResponse<boolean>>(`${this.base}${API.MENUS.BY_ID(id)}`);
    }
}
