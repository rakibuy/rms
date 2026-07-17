// ============================================================
// table.service.ts – HTTP calls to TableController
// ============================================================
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { API } from '@/app/core/constants/api-endpoints';
import { ApiResponse, PagedResult } from '@/app/core/models/api-response.model';
import {
    RestaurantTableDto, CreateTableDto, TableFilterDto, MergeTableDto, TransferTableDto
} from '../models/table.models';

@Injectable({ providedIn: 'root' })
export class TableService {
    private http = inject(HttpClient);
    private base = environment.apiBaseUrl;

    getById(id: number): Observable<ApiResponse<RestaurantTableDto>> {
        return this.http.get<ApiResponse<RestaurantTableDto>>(`${this.base}${API.TABLES.BY_ID(id)}`);
    }

    getAll(): Observable<ApiResponse<RestaurantTableDto[]>> {
        return this.http.get<ApiResponse<RestaurantTableDto[]>>(`${this.base}${API.TABLES.BASE}`);
    }

    getPaged(filter: TableFilterDto): Observable<ApiResponse<PagedResult<RestaurantTableDto>>> {
        return this.http.post<ApiResponse<PagedResult<RestaurantTableDto>>>(`${this.base}${API.TABLES.PAGED}`, filter);
    }

    create(dto: CreateTableDto): Observable<ApiResponse<RestaurantTableDto>> {
        return this.http.post<ApiResponse<RestaurantTableDto>>(`${this.base}${API.TABLES.BASE}`, dto);
    }

    update(id: number, dto: CreateTableDto): Observable<ApiResponse<RestaurantTableDto>> {
        return this.http.put<ApiResponse<RestaurantTableDto>>(`${this.base}${API.TABLES.BY_ID(id)}`, dto);
    }

    delete(id: number): Observable<ApiResponse<boolean>> {
        return this.http.delete<ApiResponse<boolean>>(`${this.base}${API.TABLES.BY_ID(id)}`);
    }

    merge(id: number, dto: MergeTableDto): Observable<ApiResponse<RestaurantTableDto>> {
        return this.http.post<ApiResponse<RestaurantTableDto>>(`${this.base}${API.TABLES.MERGE(id)}`, dto);
    }

    split(id: number): Observable<ApiResponse<RestaurantTableDto>> {
        return this.http.post<ApiResponse<RestaurantTableDto>>(`${this.base}${API.TABLES.SPLIT(id)}`, {});
    }

    transfer(id: number, dto: TransferTableDto): Observable<ApiResponse<RestaurantTableDto>> {
        return this.http.post<ApiResponse<RestaurantTableDto>>(`${this.base}${API.TABLES.TRANSFER(id)}`, dto);
    }
}
