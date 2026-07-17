import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { API } from '@/app/core/constants/api-endpoints';
import { ApiResponse } from '@/app/core/models/api-response.model';
import {
    PlacePublicOrderDto,
    PublicMenuDto,
    PublicOrderConfirmationDto,
    PublicOrderStatusDto,
    PublicTableInfoDto
} from '../models/public-menu.models';

/** Unauthenticated HTTP calls for the QR "Scan & Order" digital menu. No Bearer token is attached to
 * these requests — the auth interceptor only attaches a token when one exists in storage, and these
 * endpoints work identically with or without one (they are public by design on the backend). */
@Injectable({ providedIn: 'root' })
export class PublicMenuService {
    private http = inject(HttpClient);
    private base = environment.apiBaseUrl;

    getMenu(branchId: number): Observable<ApiResponse<PublicMenuDto>> {
        return this.http.get<ApiResponse<PublicMenuDto>>(`${this.base}${API.PUBLIC.MENU(branchId)}`);
    }

    getTableInfo(tableId: number): Observable<ApiResponse<PublicTableInfoDto>> {
        return this.http.get<ApiResponse<PublicTableInfoDto>>(`${this.base}${API.PUBLIC.TABLE_INFO(tableId)}`);
    }

    placeOrder(dto: PlacePublicOrderDto): Observable<ApiResponse<PublicOrderConfirmationDto>> {
        return this.http.post<ApiResponse<PublicOrderConfirmationDto>>(`${this.base}${API.PUBLIC.PLACE_ORDER}`, dto);
    }

    getOrderStatus(id: number): Observable<ApiResponse<PublicOrderStatusDto>> {
        return this.http.get<ApiResponse<PublicOrderStatusDto>>(`${this.base}${API.PUBLIC.ORDER_STATUS(id)}`);
    }

    qrImageUrl(tableId: number): string {
        return `${this.base}${API.PUBLIC.QR_TABLE(tableId)}`;
    }
}
