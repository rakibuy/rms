// ============================================================
// order.service.ts – HTTP calls to OrderController
// ============================================================
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { API } from '@/app/core/constants/api-endpoints';
import { ApiResponse, PagedResult } from '@/app/core/models/api-response.model';
import {
    OrderDto, CreateOrderDto, UpdateOrderDto, OrderFilterDto, UpdateOrderStatusDto,
    UpdateKitchenItemStatusDto, CheckoutDto, SplitBillDto, MergeBillDto, SendReceiptDto,
    KitchenQueueDto
} from '../models/order.models';

@Injectable({ providedIn: 'root' })
export class OrderService {
    private http = inject(HttpClient);
    private base = environment.apiBaseUrl;

    getById(id: number): Observable<ApiResponse<OrderDto>> {
        return this.http.get<ApiResponse<OrderDto>>(`${this.base}${API.ORDERS.BY_ID(id)}`);
    }

    getPaged(filter: OrderFilterDto): Observable<ApiResponse<PagedResult<OrderDto>>> {
        return this.http.post<ApiResponse<PagedResult<OrderDto>>>(`${this.base}${API.ORDERS.PAGED}`, filter);
    }

    createDraft(dto: CreateOrderDto): Observable<ApiResponse<OrderDto>> {
        return this.http.post<ApiResponse<OrderDto>>(`${this.base}${API.ORDERS.BASE}`, dto);
    }

    updateDraft(id: number, dto: UpdateOrderDto): Observable<ApiResponse<OrderDto>> {
        return this.http.put<ApiResponse<OrderDto>>(`${this.base}${API.ORDERS.BY_ID(id)}`, dto);
    }

    delete(id: number): Observable<ApiResponse<boolean>> {
        return this.http.delete<ApiResponse<boolean>>(`${this.base}${API.ORDERS.BY_ID(id)}`);
    }

    sendToKitchen(id: number): Observable<ApiResponse<OrderDto>> {
        return this.http.post<ApiResponse<OrderDto>>(`${this.base}${API.ORDERS.SEND_TO_KITCHEN(id)}`, {});
    }

    updateStatus(id: number, dto: UpdateOrderStatusDto): Observable<ApiResponse<OrderDto>> {
        return this.http.patch<ApiResponse<OrderDto>>(`${this.base}${API.ORDERS.STATUS(id)}`, dto);
    }

    updateKitchenItemStatus(id: number, itemId: number, dto: UpdateKitchenItemStatusDto): Observable<ApiResponse<OrderDto>> {
        return this.http.patch<ApiResponse<OrderDto>>(`${this.base}${API.ORDERS.ITEM_KITCHEN_STATUS(id, itemId)}`, dto);
    }

    checkout(id: number, dto: CheckoutDto): Observable<ApiResponse<OrderDto>> {
        return this.http.post<ApiResponse<OrderDto>>(`${this.base}${API.ORDERS.CHECKOUT(id)}`, dto);
    }

    splitBill(id: number, dto: SplitBillDto): Observable<ApiResponse<OrderDto>> {
        return this.http.post<ApiResponse<OrderDto>>(`${this.base}${API.ORDERS.SPLIT(id)}`, dto);
    }

    mergeBill(id: number, dto: MergeBillDto): Observable<ApiResponse<OrderDto>> {
        return this.http.post<ApiResponse<OrderDto>>(`${this.base}${API.ORDERS.MERGE(id)}`, dto);
    }

    getKitchenQueue(branchId: number): Observable<ApiResponse<KitchenQueueDto>> {
        return this.http.get<ApiResponse<KitchenQueueDto>>(`${this.base}${API.ORDERS.KITCHEN_QUEUE(branchId)}`);
    }

    getReceiptUrl(id: number): string {
        return `${this.base}${API.ORDERS.RECEIPT(id)}`;
    }

    downloadReceipt(id: number): Observable<Blob> {
        return this.http.get(`${this.base}${API.ORDERS.RECEIPT(id)}`, { responseType: 'blob' });
    }

    sendReceipt(id: number, dto: SendReceiptDto): Observable<ApiResponse<boolean>> {
        return this.http.post<ApiResponse<boolean>>(`${this.base}${API.ORDERS.SEND_RECEIPT(id)}`, dto);
    }
}
