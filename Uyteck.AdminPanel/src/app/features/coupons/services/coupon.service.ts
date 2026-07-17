// ============================================================
// coupon.service.ts – HTTP calls to CouponController
// ============================================================
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { API } from '@/app/core/constants/api-endpoints';
import { ApiResponse, PagedResult } from '@/app/core/models/api-response.model';
import { CouponDto, CreateCouponDto, CouponFilterDto, ValidateCouponDto, CouponValidationResultDto } from '../models/coupon.models';

@Injectable({ providedIn: 'root' })
export class CouponService {
    private http = inject(HttpClient);
    private base = environment.apiBaseUrl;

    getById(id: number): Observable<ApiResponse<CouponDto>> {
        return this.http.get<ApiResponse<CouponDto>>(`${this.base}${API.COUPONS.BY_ID(id)}`);
    }

    getPaged(filter: CouponFilterDto): Observable<ApiResponse<PagedResult<CouponDto>>> {
        return this.http.post<ApiResponse<PagedResult<CouponDto>>>(`${this.base}${API.COUPONS.PAGED}`, filter);
    }

    create(dto: CreateCouponDto): Observable<ApiResponse<CouponDto>> {
        return this.http.post<ApiResponse<CouponDto>>(`${this.base}${API.COUPONS.BASE}`, dto);
    }

    update(id: number, dto: CreateCouponDto): Observable<ApiResponse<CouponDto>> {
        return this.http.put<ApiResponse<CouponDto>>(`${this.base}${API.COUPONS.BY_ID(id)}`, dto);
    }

    delete(id: number): Observable<ApiResponse<boolean>> {
        return this.http.delete<ApiResponse<boolean>>(`${this.base}${API.COUPONS.BY_ID(id)}`);
    }

    validate(dto: ValidateCouponDto): Observable<ApiResponse<CouponValidationResultDto>> {
        return this.http.post<ApiResponse<CouponValidationResultDto>>(`${this.base}${API.COUPONS.VALIDATE}`, dto);
    }
}
