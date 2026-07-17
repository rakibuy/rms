// ============================================================
// addon.models.ts – mirrors backend Addon DTOs
// ============================================================

export interface AddonDto {
    id: number;
    name: string;
    extraPrice: number;
    isActive: boolean;
    createdAt: string | null;
    updatedAt: string | null;
}

export interface CreateAddonDto {
    name: string;
    extraPrice: number;
    isActive: boolean;
}

export interface AddonFilterDto {
    search?: string;
    sortField?: string;
    sortOrder?: number; // 1 = ASC, -1 = DESC
    page: number;
    pageSize: number;
}
