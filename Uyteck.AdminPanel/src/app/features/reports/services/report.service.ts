// ============================================================
// report.service.ts – HTTP calls to ReportController (api/reports)
// ============================================================
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { API } from '@/app/core/constants/api-endpoints';
import { ApiResponse } from '@/app/core/models/api-response.model';
import {
    SalesReportDto, SalesGroupBy, InventoryReportDto, CustomerReportDto,
    EmployeeReportDto, VatTaxReportDto, PurchaseReportDto, KitchenReportDto, DeliveryReportDto
} from '../models/report.models';

@Injectable({ providedIn: 'root' })
export class ReportService {
    private http = inject(HttpClient);
    private base = environment.apiBaseUrl;

    private buildParams(branchId: number | null | undefined, dateFrom?: string, dateTo?: string, extra?: Record<string, string>): string {
        const params = new URLSearchParams();
        if (branchId != null) params.set('branchId', String(branchId));
        if (dateFrom) params.set('dateFrom', dateFrom);
        if (dateTo) params.set('dateTo', dateTo);
        if (extra) {
            for (const [key, value] of Object.entries(extra)) params.set(key, value);
        }
        return params.toString();
    }

    getSalesReport(branchId: number | null | undefined, dateFrom: string, dateTo: string, groupBy: SalesGroupBy = 'DAILY'): Observable<ApiResponse<SalesReportDto>> {
        return this.http.get<ApiResponse<SalesReportDto>>(
            `${this.base}${API.REPORTS.SALES}?${this.buildParams(branchId, dateFrom, dateTo, { groupBy })}`
        );
    }

    getInventoryReport(branchId: number | null | undefined): Observable<ApiResponse<InventoryReportDto>> {
        const qs = this.buildParams(branchId);
        return this.http.get<ApiResponse<InventoryReportDto>>(
            `${this.base}${API.REPORTS.INVENTORY}${qs ? '?' + qs : ''}`
        );
    }

    getCustomerReport(branchId: number | null | undefined, dateFrom: string, dateTo: string): Observable<ApiResponse<CustomerReportDto>> {
        return this.http.get<ApiResponse<CustomerReportDto>>(
            `${this.base}${API.REPORTS.CUSTOMERS}?${this.buildParams(branchId, dateFrom, dateTo)}`
        );
    }

    getEmployeeReport(branchId: number | null | undefined, dateFrom: string, dateTo: string): Observable<ApiResponse<EmployeeReportDto>> {
        return this.http.get<ApiResponse<EmployeeReportDto>>(
            `${this.base}${API.REPORTS.EMPLOYEES}?${this.buildParams(branchId, dateFrom, dateTo)}`
        );
    }

    getVatTaxReport(branchId: number | null | undefined, dateFrom: string, dateTo: string): Observable<ApiResponse<VatTaxReportDto>> {
        return this.http.get<ApiResponse<VatTaxReportDto>>(
            `${this.base}${API.REPORTS.VAT_TAX}?${this.buildParams(branchId, dateFrom, dateTo)}`
        );
    }

    getPurchaseReport(branchId: number | null | undefined, dateFrom: string, dateTo: string): Observable<ApiResponse<PurchaseReportDto>> {
        return this.http.get<ApiResponse<PurchaseReportDto>>(
            `${this.base}${API.REPORTS.PURCHASES}?${this.buildParams(branchId, dateFrom, dateTo)}`
        );
    }

    getKitchenReport(branchId: number | null | undefined, dateFrom: string, dateTo: string): Observable<ApiResponse<KitchenReportDto>> {
        return this.http.get<ApiResponse<KitchenReportDto>>(
            `${this.base}${API.REPORTS.KITCHEN}?${this.buildParams(branchId, dateFrom, dateTo)}`
        );
    }

    getDeliveryReport(branchId: number | null | undefined, dateFrom: string, dateTo: string): Observable<ApiResponse<DeliveryReportDto>> {
        return this.http.get<ApiResponse<DeliveryReportDto>>(
            `${this.base}${API.REPORTS.DELIVERY}?${this.buildParams(branchId, dateFrom, dateTo)}`
        );
    }
}
