// ============================================================
// expense-category.service.ts – HTTP calls to ExpenseCategoryController
// ============================================================
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { API } from '@/app/core/constants/api-endpoints';
import { ApiResponse } from '@/app/core/models/api-response.model';
import { ExpenseCategoryDto, CreateExpenseCategoryDto } from '../models/expense-category.models';

@Injectable({ providedIn: 'root' })
export class ExpenseCategoryService {
    private http = inject(HttpClient);
    private base = environment.apiBaseUrl;

    getById(id: number): Observable<ApiResponse<ExpenseCategoryDto>> {
        return this.http.get<ApiResponse<ExpenseCategoryDto>>(`${this.base}${API.EXPENSE_CATEGORIES.BY_ID(id)}`);
    }

    getAll(): Observable<ApiResponse<ExpenseCategoryDto[]>> {
        return this.http.get<ApiResponse<ExpenseCategoryDto[]>>(`${this.base}${API.EXPENSE_CATEGORIES.BASE}`);
    }

    create(dto: CreateExpenseCategoryDto): Observable<ApiResponse<ExpenseCategoryDto>> {
        return this.http.post<ApiResponse<ExpenseCategoryDto>>(`${this.base}${API.EXPENSE_CATEGORIES.BASE}`, dto);
    }

    update(id: number, dto: CreateExpenseCategoryDto): Observable<ApiResponse<ExpenseCategoryDto>> {
        return this.http.put<ApiResponse<ExpenseCategoryDto>>(`${this.base}${API.EXPENSE_CATEGORIES.BY_ID(id)}`, dto);
    }

    delete(id: number): Observable<ApiResponse<boolean>> {
        return this.http.delete<ApiResponse<boolean>>(`${this.base}${API.EXPENSE_CATEGORIES.BY_ID(id)}`);
    }
}
