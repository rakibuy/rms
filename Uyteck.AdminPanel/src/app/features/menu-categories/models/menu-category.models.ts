// ============================================================
// menu-category.models.ts – mirrors backend MenuItemCategory DTOs
// ============================================================

export interface MenuCategoryDto {
    id: number;
    name: string;
    description: string | null;
    displayOrder: number;
    isActive: boolean;
    branchId: number | null;
    branchName: string | null;
    createdAt: string | null;
    updatedAt: string | null;
}

export interface CreateMenuCategoryDto {
    name: string;
    description?: string;
    displayOrder: number;
    isActive: boolean;
    branchId?: number | null;
}

export interface MenuCategoryFilterDto {
    search?: string;
    sortField?: string;
    sortOrder?: number; // 1 = ASC, -1 = DESC
    page: number;
    pageSize: number;
}
