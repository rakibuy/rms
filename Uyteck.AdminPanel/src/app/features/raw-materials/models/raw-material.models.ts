// ============================================================
// raw-material.models.ts – mirrors backend RawMaterial DTOs
// ============================================================

export interface RawMaterialDto {
    id: number;
    name: string;
    unit: string;
    currentStock: number;
    reorderLevel: number;
    costPerUnit: number;
    branchId: number;
    branchName: string | null;
    isLowStock: boolean;
    isActive: boolean;
    createdAt: string | null;
    updatedAt: string | null;
}

export interface CreateRawMaterialDto {
    name: string;
    unit: string;
    reorderLevel: number;
    branchId: number;
    isActive: boolean;
}

export interface RawMaterialFilterDto {
    search?: string;
    branchId?: number | null;
    sortField?: string;
    sortOrder?: number; // 1 = ASC, -1 = DESC
    page: number;
    pageSize: number;
}

export interface StockAdjustmentDto {
    quantity: number;
    isIncrease: boolean;
    notes?: string;
}

export interface ExpiringBatchDto {
    rawMaterialId: number;
    rawMaterialName: string;
    quantity: number;
    expiryDate: string;
    purchasedAt: string | null;
}
