// ============================================================
// purchase-order.service.ts – HTTP calls to PurchaseOrderController
// ============================================================
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { API } from '@/app/core/constants/api-endpoints';
import { ApiResponse, PagedResult } from '@/app/core/models/api-response.model';
import {
    PurchaseOrderDto, CreatePurchaseOrderDto, PurchaseOrderFilterDto,
    ReceiveGoodsDto, RecordPurchasePaymentDto
} from '../models/purchase-order.models';

@Injectable({ providedIn: 'root' })
export class PurchaseOrderService {
    private http = inject(HttpClient);
    private base = environment.apiBaseUrl;

    getById(id: number): Observable<ApiResponse<PurchaseOrderDto>> {
        return this.http.get<ApiResponse<PurchaseOrderDto>>(`${this.base}${API.PURCHASE_ORDERS.BY_ID(id)}`);
    }

    getPaged(filter: PurchaseOrderFilterDto): Observable<ApiResponse<PagedResult<PurchaseOrderDto>>> {
        return this.http.post<ApiResponse<PagedResult<PurchaseOrderDto>>>(`${this.base}${API.PURCHASE_ORDERS.PAGED}`, filter);
    }

    create(dto: CreatePurchaseOrderDto): Observable<ApiResponse<PurchaseOrderDto>> {
        return this.http.post<ApiResponse<PurchaseOrderDto>>(`${this.base}${API.PURCHASE_ORDERS.BASE}`, dto);
    }

    submit(id: number): Observable<ApiResponse<PurchaseOrderDto>> {
        return this.http.post<ApiResponse<PurchaseOrderDto>>(`${this.base}${API.PURCHASE_ORDERS.SUBMIT(id)}`, {});
    }

    receiveGoods(id: number, dto: ReceiveGoodsDto): Observable<ApiResponse<PurchaseOrderDto>> {
        return this.http.post<ApiResponse<PurchaseOrderDto>>(`${this.base}${API.PURCHASE_ORDERS.RECEIVE_GOODS(id)}`, dto);
    }

    recordPayment(id: number, dto: RecordPurchasePaymentDto): Observable<ApiResponse<PurchaseOrderDto>> {
        return this.http.post<ApiResponse<PurchaseOrderDto>>(`${this.base}${API.PURCHASE_ORDERS.PAYMENTS(id)}`, dto);
    }

    cancel(id: number): Observable<ApiResponse<PurchaseOrderDto>> {
        return this.http.delete<ApiResponse<PurchaseOrderDto>>(`${this.base}${API.PURCHASE_ORDERS.CANCEL(id)}`);
    }
}
