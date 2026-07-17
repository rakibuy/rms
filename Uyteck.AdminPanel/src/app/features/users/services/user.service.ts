// ============================================================
// user.service.ts – HTTP calls to UserController
// ============================================================
import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { API } from '@/app/core/constants/api-endpoints';
import { ApiResponse, PagedResult } from '@/app/core/models/api-response.model';
import { UserDto, UserProfileDto, UpdateMyProfileDto, CreateUserDto, UpdateUserDto, UserFilterDto } from '../models/user.models';

@Injectable({ providedIn: 'root' })
export class UserService {
    private http = inject(HttpClient);
    private base = environment.apiBaseUrl;

    getById(id: number): Observable<ApiResponse<UserDto>> {
        return this.http.get<ApiResponse<UserDto>>(`${this.base}${API.USERS.BY_ID(id)}`);
    }

    getAll(page = 1, pageSize = 10): Observable<ApiResponse<PagedResult<UserDto>>> {
        const params = new HttpParams().set('page', page).set('pageSize', pageSize);
        return this.http.get<ApiResponse<PagedResult<UserDto>>>(`${this.base}${API.USERS.BASE}`, { params });
    }

    getPaged(filter: UserFilterDto): Observable<ApiResponse<PagedResult<UserDto>>> {
        return this.http.post<ApiResponse<PagedResult<UserDto>>>(`${this.base}${API.USERS.PAGED}`, filter);
    }

    create(dto: CreateUserDto): Observable<ApiResponse<UserDto>> {
        return this.http.post<ApiResponse<UserDto>>(`${this.base}${API.USERS.BASE}`, dto);
    }

    update(id: number, dto: UpdateUserDto): Observable<ApiResponse<UserDto>> {
        return this.http.put<ApiResponse<UserDto>>(`${this.base}${API.USERS.BY_ID(id)}`, dto);
    }

    delete(id: number): Observable<ApiResponse<boolean>> {
        return this.http.delete<ApiResponse<boolean>>(`${this.base}${API.USERS.BY_ID(id)}`);
    }

    assignRoles(userId: number, roleIds: number[]): Observable<ApiResponse<boolean>> {
        return this.http.post<ApiResponse<boolean>>(
            `${this.base}${API.USERS.ASSIGN_ROLES(userId)}`,
            { roleIds }
        );
    }

    getMyProfile(): Observable<ApiResponse<UserProfileDto>> {
        return this.http.get<ApiResponse<UserProfileDto>>(`${this.base}${API.USERS.MY_PROFILE}`);
    }

    updateMyProfile(dto: UpdateMyProfileDto): Observable<ApiResponse<UserDto>> {
        return this.http.put<ApiResponse<UserDto>>(`${this.base}${API.USERS.UPDATE_PROFILE}`, dto);
    }
}
