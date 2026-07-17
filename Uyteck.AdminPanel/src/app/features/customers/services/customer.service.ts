// ============================================================
// customer.service.ts – HTTP calls to CustomerController
// ============================================================
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { API } from '@/app/core/constants/api-endpoints';
import { ApiResponse, PagedResult } from '@/app/core/models/api-response.model';
import {
    CustomerDto, CreateCustomerDto, CustomerFilterDto,
    TopUpWalletDto, RedeemPointsDto, RedeemPointsResultDto,
    CustomerOrderHistoryItemDto, CustomerFavoriteItemDto
} from '../models/customer.models';

@Injectable({ providedIn: 'root' })
export class CustomerService {
    private http = inject(HttpClient);
    private base = environment.apiBaseUrl;

    getById(id: number): Observable<ApiResponse<CustomerDto>> {
        return this.http.get<ApiResponse<CustomerDto>>(`${this.base}${API.CUSTOMERS.BY_ID(id)}`);
    }

    getPaged(filter: CustomerFilterDto): Observable<ApiResponse<PagedResult<CustomerDto>>> {
        return this.http.post<ApiResponse<PagedResult<CustomerDto>>>(`${this.base}${API.CUSTOMERS.PAGED}`, filter);
    }

    searchByPhone(phone: string): Observable<ApiResponse<CustomerDto[]>> {
        return this.http.get<ApiResponse<CustomerDto[]>>(`${this.base}${API.CUSTOMERS.SEARCH}`, { params: { phone } });
    }

    create(dto: CreateCustomerDto): Observable<ApiResponse<CustomerDto>> {
        return this.http.post<ApiResponse<CustomerDto>>(`${this.base}${API.CUSTOMERS.BASE}`, dto);
    }

    update(id: number, dto: CreateCustomerDto): Observable<ApiResponse<CustomerDto>> {
        return this.http.put<ApiResponse<CustomerDto>>(`${this.base}${API.CUSTOMERS.BY_ID(id)}`, dto);
    }

    delete(id: number): Observable<ApiResponse<boolean>> {
        return this.http.delete<ApiResponse<boolean>>(`${this.base}${API.CUSTOMERS.BY_ID(id)}`);
    }

    getOrderHistory(id: number): Observable<ApiResponse<CustomerOrderHistoryItemDto[]>> {
        return this.http.get<ApiResponse<CustomerOrderHistoryItemDto[]>>(`${this.base}${API.CUSTOMERS.ORDER_HISTORY(id)}`);
    }

    getFavoriteItems(id: number): Observable<ApiResponse<CustomerFavoriteItemDto[]>> {
        return this.http.get<ApiResponse<CustomerFavoriteItemDto[]>>(`${this.base}${API.CUSTOMERS.FAVORITE_ITEMS(id)}`);
    }

    topUpWallet(id: number, dto: TopUpWalletDto): Observable<ApiResponse<CustomerDto>> {
        return this.http.post<ApiResponse<CustomerDto>>(`${this.base}${API.CUSTOMERS.WALLET_TOP_UP(id)}`, dto);
    }

    redeemPoints(id: number, dto: RedeemPointsDto): Observable<ApiResponse<RedeemPointsResultDto>> {
        return this.http.post<ApiResponse<RedeemPointsResultDto>>(`${this.base}${API.CUSTOMERS.REDEEM_POINTS(id)}`, dto);
    }
}
