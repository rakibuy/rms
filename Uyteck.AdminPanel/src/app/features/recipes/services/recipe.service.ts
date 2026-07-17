// ============================================================
// recipe.service.ts – HTTP calls to RecipeController
// ============================================================
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { API } from '@/app/core/constants/api-endpoints';
import { ApiResponse, PagedResult } from '@/app/core/models/api-response.model';
import { RecipeDto, CreateRecipeDto, RecipeFilterDto, FoodCostDto } from '../models/recipe.models';

@Injectable({ providedIn: 'root' })
export class RecipeService {
    private http = inject(HttpClient);
    private base = environment.apiBaseUrl;

    getById(id: number): Observable<ApiResponse<RecipeDto>> {
        return this.http.get<ApiResponse<RecipeDto>>(`${this.base}${API.RECIPES.BY_ID(id)}`);
    }

    getByMenuItem(menuItemId: number): Observable<ApiResponse<RecipeDto>> {
        return this.http.get<ApiResponse<RecipeDto>>(`${this.base}${API.RECIPES.BY_MENU_ITEM(menuItemId)}`);
    }

    getPaged(filter: RecipeFilterDto): Observable<ApiResponse<PagedResult<RecipeDto>>> {
        return this.http.post<ApiResponse<PagedResult<RecipeDto>>>(`${this.base}${API.RECIPES.PAGED}`, filter);
    }

    getFoodCost(menuItemId: number): Observable<ApiResponse<FoodCostDto>> {
        return this.http.get<ApiResponse<FoodCostDto>>(`${this.base}${API.RECIPES.FOOD_COST(menuItemId)}`);
    }

    create(dto: CreateRecipeDto): Observable<ApiResponse<RecipeDto>> {
        return this.http.post<ApiResponse<RecipeDto>>(`${this.base}${API.RECIPES.BASE}`, dto);
    }

    update(id: number, dto: CreateRecipeDto): Observable<ApiResponse<RecipeDto>> {
        return this.http.put<ApiResponse<RecipeDto>>(`${this.base}${API.RECIPES.BY_ID(id)}`, dto);
    }

    delete(id: number): Observable<ApiResponse<boolean>> {
        return this.http.delete<ApiResponse<boolean>>(`${this.base}${API.RECIPES.BY_ID(id)}`);
    }
}
