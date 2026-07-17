// ============================================================
// menu-item.models.ts – mirrors backend MenuItem DTOs
// ============================================================

export type MenuItemAvailability = 'AVAILABLE' | 'OUT_OF_STOCK' | 'HIDDEN';

export const MENU_ITEM_AVAILABILITY_OPTIONS: { label: string; value: MenuItemAvailability }[] = [
    { label: 'Available',    value: 'AVAILABLE' },
    { label: 'Out of Stock', value: 'OUT_OF_STOCK' },
    { label: 'Hidden',       value: 'HIDDEN' }
];

export interface MenuItemVariantDto {
    id: number;
    menuItemId: number;
    name: string;
    price: number;
    isDefault: boolean;
    displayOrder: number;
}

export interface MenuItemVariantInputDto {
    name: string;
    price: number;
    isDefault: boolean;
    displayOrder: number;
}

export interface MenuItemDto {
    id: number;
    categoryId: number;
    categoryName: string | null;
    name: string;
    description: string | null;
    imageUrl: string | null;
    sku: string | null;
    price: number;
    costPrice: number;
    taxPercent: number;
    vatPercent: number;
    availability: MenuItemAvailability;
    branchId: number | null;
    branchName: string | null;
    isActive: boolean;
    createdAt: string | null;
    updatedAt: string | null;
    variants: MenuItemVariantDto[];
    addons: number[];
}

export interface CreateMenuItemDto {
    categoryId: number;
    name: string;
    description?: string;
    imageUrl?: string;
    sku?: string;
    price: number;
    costPrice: number;
    taxPercent: number;
    vatPercent: number;
    availability: MenuItemAvailability;
    branchId?: number | null;
    isActive: boolean;
    variants: MenuItemVariantInputDto[];
    addonIds: number[];
}

export interface MenuItemFilterDto {
    search?: string;
    categoryId?: number | null;
    branchId?: number | null;
    sortField?: string;
    sortOrder?: number; // 1 = ASC, -1 = DESC
    page: number;
    pageSize: number;
}
