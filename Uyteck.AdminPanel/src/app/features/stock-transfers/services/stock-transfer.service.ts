// ============================================================
// stock-transfer.service.ts – HTTP calls to StockTransferController
// ============================================================
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { API } from '@/app/core/constants/api-endpoints';
import { ApiResponse, PagedResult } from '@/app/core/models/api-response.model';
import { StockTransferDto, CreateStockTransferDto, StockTransferFilterDto } from '../models/stock-transfer.models';

@Injectable({ providedIn: 'root' })
export class StockTransferService {
    private http = inject(HttpClient);
    private base = environment.apiBaseUrl;

    getById(id: number): Observable<ApiResponse<StockTransferDto>> {
        return this.http.get<ApiResponse<StockTransferDto>>(`${this.base}${API.STOCK_TRANSFERS.BY_ID(id)}`);
    }

    getPaged(filter: StockTransferFilterDto): Observable<ApiResponse<PagedResult<StockTransferDto>>> {
        return this.http.post<ApiResponse<PagedResult<StockTransferDto>>>(`${this.base}${API.STOCK_TRANSFERS.PAGED}`, filter);
    }

    create(dto: CreateStockTransferDto): Observable<ApiResponse<StockTransferDto>> {
        return this.http.post<ApiResponse<StockTransferDto>>(`${this.base}${API.STOCK_TRANSFERS.BASE}`, dto);
    }

    approve(id: number): Observable<ApiResponse<StockTransferDto>> {
        return this.http.post<ApiResponse<StockTransferDto>>(`${this.base}${API.STOCK_TRANSFERS.APPROVE(id)}`, {});
    }

    ship(id: number): Observable<ApiResponse<StockTransferDto>> {
        return this.http.post<ApiResponse<StockTransferDto>>(`${this.base}${API.STOCK_TRANSFERS.SHIP(id)}`, {});
    }

    receive(id: number): Observable<ApiResponse<StockTransferDto>> {
        return this.http.post<ApiResponse<StockTransferDto>>(`${this.base}${API.STOCK_TRANSFERS.RECEIVE(id)}`, {});
    }

    cancel(id: number): Observable<ApiResponse<StockTransferDto>> {
        return this.http.delete<ApiResponse<StockTransferDto>>(`${this.base}${API.STOCK_TRANSFERS.CANCEL(id)}`);
    }
}
