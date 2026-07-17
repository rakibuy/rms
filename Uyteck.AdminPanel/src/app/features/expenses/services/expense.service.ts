// ============================================================
// expense.service.ts – HTTP calls to ExpenseController
// ============================================================
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { API } from '@/app/core/constants/api-endpoints';
import { ApiResponse, PagedResult } from '@/app/core/models/api-response.model';
import { ExpenseDto, CreateExpenseDto, UpdateExpenseDto, ExpenseFilterDto } from '../models/expense.models';

@Injectable({ providedIn: 'root' })
export class ExpenseService {
    private http = inject(HttpClient);
    private base = environment.apiBaseUrl;

    getById(id: number): Observable<ApiResponse<ExpenseDto>> {
        return this.http.get<ApiResponse<ExpenseDto>>(`${this.base}${API.EXPENSES.BY_ID(id)}`);
    }

    getPaged(filter: ExpenseFilterDto): Observable<ApiResponse<PagedResult<ExpenseDto>>> {
        return this.http.post<ApiResponse<PagedResult<ExpenseDto>>>(`${this.base}${API.EXPENSES.PAGED}`, filter);
    }

    create(dto: CreateExpenseDto): Observable<ApiResponse<ExpenseDto>> {
        return this.http.post<ApiResponse<ExpenseDto>>(`${this.base}${API.EXPENSES.BASE}`, dto);
    }

    update(id: number, dto: UpdateExpenseDto): Observable<ApiResponse<ExpenseDto>> {
        return this.http.put<ApiResponse<ExpenseDto>>(`${this.base}${API.EXPENSES.BY_ID(id)}`, dto);
    }

    delete(id: number): Observable<ApiResponse<boolean>> {
        return this.http.delete<ApiResponse<boolean>>(`${this.base}${API.EXPENSES.BY_ID(id)}`);
    }

    approve(id: number): Observable<ApiResponse<ExpenseDto>> {
        return this.http.post<ApiResponse<ExpenseDto>>(`${this.base}${API.EXPENSES.APPROVE(id)}`, {});
    }

    reject(id: number): Observable<ApiResponse<ExpenseDto>> {
        return this.http.post<ApiResponse<ExpenseDto>>(`${this.base}${API.EXPENSES.REJECT(id)}`, {});
    }
}
