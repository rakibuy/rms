import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { API } from '@/app/core/constants/api-endpoints';
import { ApiResponse } from '@/app/core/models/api-response.model';
import { PublicInitiatePaymentResultDto, PublicOrderStatusDto } from '../models/public-payment.models';

/** Unauthenticated HTTP calls for the public /pay/:orderId page (Phase 13). No Bearer token is attached —
 * these endpoints are public by design on the backend (PublicOrderController). */
@Injectable({ providedIn: 'root' })
export class PublicPaymentService {
    private http = inject(HttpClient);
    private base = environment.apiBaseUrl;

    getOrderStatus(orderId: number): Observable<ApiResponse<PublicOrderStatusDto>> {
        return this.http.get<ApiResponse<PublicOrderStatusDto>>(`${this.base}${API.PUBLIC.ORDER_STATUS(orderId)}`);
    }

    initiatePayment(orderId: number, gateway: string): Observable<ApiResponse<PublicInitiatePaymentResultDto>> {
        return this.http.post<ApiResponse<PublicInitiatePaymentResultDto>>(
            `${this.base}${API.PUBLIC.INITIATE_PAYMENT(orderId)}`, { gateway }
        );
    }
}
