// ============================================================
// branch.service.ts – HTTP calls to BranchController
// ============================================================
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { API } from '@/app/core/constants/api-endpoints';
import { ApiResponse, PagedResult } from '@/app/core/models/api-response.model';
import { BranchDto, CreateBranchDto, BranchFilterDto } from '../models/branch.models';

@Injectable({ providedIn: 'root' })
export class BranchService {
    private http = inject(HttpClient);
    private base = environment.apiBaseUrl;

    getById(id: number): Observable<ApiResponse<BranchDto>> {
        return this.http.get<ApiResponse<BranchDto>>(`${this.base}${API.BRANCHES.BY_ID(id)}`);
    }

    getAll(): Observable<ApiResponse<BranchDto[]>> {
        return this.http.get<ApiResponse<BranchDto[]>>(`${this.base}${API.BRANCHES.BASE}`);
    }

    getPaged(filter: BranchFilterDto): Observable<ApiResponse<PagedResult<BranchDto>>> {
        return this.http.post<ApiResponse<PagedResult<BranchDto>>>(`${this.base}${API.BRANCHES.PAGED}`, filter);
    }

    create(dto: CreateBranchDto): Observable<ApiResponse<BranchDto>> {
        return this.http.post<ApiResponse<BranchDto>>(`${this.base}${API.BRANCHES.BASE}`, dto);
    }

    update(id: number, dto: CreateBranchDto): Observable<ApiResponse<BranchDto>> {
        return this.http.put<ApiResponse<BranchDto>>(`${this.base}${API.BRANCHES.BY_ID(id)}`, dto);
    }

    delete(id: number): Observable<ApiResponse<boolean>> {
        return this.http.delete<ApiResponse<boolean>>(`${this.base}${API.BRANCHES.BY_ID(id)}`);
    }
}
