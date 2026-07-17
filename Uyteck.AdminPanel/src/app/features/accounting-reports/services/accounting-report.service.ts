// ============================================================
// accounting-report.service.ts – HTTP calls to AccountingReportController
// ============================================================
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { API } from '@/app/core/constants/api-endpoints';
import { ApiResponse } from '@/app/core/models/api-response.model';
import {
    IncomeSummaryDto, CashBookDto, BankBookDto, ProfitAndLossDto, BalanceSheetSnapshotDto
} from '../models/accounting-report.models';

@Injectable({ providedIn: 'root' })
export class AccountingReportService {
    private http = inject(HttpClient);
    private base = environment.apiBaseUrl;

    private buildParams(branchId: number | null | undefined, dateFrom: string, dateTo: string): string {
        const params = new URLSearchParams();
        if (branchId != null) params.set('branchId', String(branchId));
        params.set('dateFrom', dateFrom);
        params.set('dateTo', dateTo);
        return params.toString();
    }

    getIncomeSummary(branchId: number | null | undefined, dateFrom: string, dateTo: string): Observable<ApiResponse<IncomeSummaryDto>> {
        return this.http.get<ApiResponse<IncomeSummaryDto>>(
            `${this.base}${API.ACCOUNTING_REPORTS.INCOME_SUMMARY}?${this.buildParams(branchId, dateFrom, dateTo)}`
        );
    }

    getCashBook(branchId: number | null | undefined, dateFrom: string, dateTo: string): Observable<ApiResponse<CashBookDto>> {
        return this.http.get<ApiResponse<CashBookDto>>(
            `${this.base}${API.ACCOUNTING_REPORTS.CASH_BOOK}?${this.buildParams(branchId, dateFrom, dateTo)}`
        );
    }

    getBankBook(branchId: number | null | undefined, dateFrom: string, dateTo: string): Observable<ApiResponse<BankBookDto>> {
        return this.http.get<ApiResponse<BankBookDto>>(
            `${this.base}${API.ACCOUNTING_REPORTS.BANK_BOOK}?${this.buildParams(branchId, dateFrom, dateTo)}`
        );
    }

    getProfitAndLoss(branchId: number | null | undefined, dateFrom: string, dateTo: string): Observable<ApiResponse<ProfitAndLossDto>> {
        return this.http.get<ApiResponse<ProfitAndLossDto>>(
            `${this.base}${API.ACCOUNTING_REPORTS.PROFIT_AND_LOSS}?${this.buildParams(branchId, dateFrom, dateTo)}`
        );
    }

    getBalanceSheetSnapshot(branchId: number | null | undefined): Observable<ApiResponse<BalanceSheetSnapshotDto>> {
        const url = branchId != null
            ? `${this.base}${API.ACCOUNTING_REPORTS.BALANCE_SHEET_SNAPSHOT}?branchId=${branchId}`
            : `${this.base}${API.ACCOUNTING_REPORTS.BALANCE_SHEET_SNAPSHOT}`;
        return this.http.get<ApiResponse<BalanceSheetSnapshotDto>>(url);
    }
}
