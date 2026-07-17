// ============================================================
// recipe.models.ts – mirrors backend Recipe DTOs
// ============================================================

export interface RecipeIngredientDto {
    id: number;
    rawMaterialId: number;
    rawMaterialName: string | null;
    unit: string | null;
    quantity: number;
    costPerUnit: number;
    lineCost: number;
}

export interface RecipeDto {
    id: number;
    menuItemId: number;
    menuItemName: string | null;
    menuItemPrice: number;
    preparationTimeMinutes: number | null;
    instructions: string | null;
    isActive: boolean;
    ingredients: RecipeIngredientDto[];
    createdAt: string | null;
    updatedAt: string | null;
}

export interface RecipeIngredientInputDto {
    rawMaterialId: number;
    quantity: number;
}

export interface CreateRecipeDto {
    menuItemId: number;
    preparationTimeMinutes?: number | null;
    instructions?: string;
    isActive: boolean;
    ingredients: RecipeIngredientInputDto[];
}

export interface RecipeFilterDto {
    search?: string;
    sortField?: string;
    sortOrder?: number; // 1 = ASC, -1 = DESC
    page: number;
    pageSize: number;
}

export interface FoodCostDto {
    menuItemId: number;
    menuItemName: string;
    menuItemPrice: number;
    foodCost: number;
    margin: number;
    marginPercent: number;
}
