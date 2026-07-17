// ============================================================
// table.models.ts – mirrors backend RestaurantTable DTOs
// ============================================================

export type TableStatus = 'AVAILABLE' | 'RESERVED' | 'OCCUPIED' | 'CLEANING';

export const TABLE_STATUS_OPTIONS: { label: string; value: TableStatus }[] = [
    { label: 'Available', value: 'AVAILABLE' },
    { label: 'Reserved',  value: 'RESERVED' },
    { label: 'Occupied',  value: 'OCCUPIED' },
    { label: 'Cleaning',  value: 'CLEANING' }
];

export interface RestaurantTableDto {
    id: number;
    tableNumber: string;
    capacity: number;
    floor: string | null;
    area: string | null;
    status: TableStatus;
    branchId: number;
    branchName: string | null;
    mergedIntoTableId: number | null;
    mergedIntoTableNumber: string | null;
    isActive: boolean;
    createdAt: string | null;
    updatedAt: string | null;
}

export interface CreateTableDto {
    tableNumber: string;
    capacity: number;
    floor?: string;
    area?: string;
    status: TableStatus;
    branchId: number;
    isActive: boolean;
}

export interface TableFilterDto {
    search?: string;
    branchId?: number | null;
    status?: string | null;
    sortField?: string;
    sortOrder?: number; // 1 = ASC, -1 = DESC
    page: number;
    pageSize: number;
}

export interface MergeTableDto {
    targetTableId: number;
}

export interface TransferTableDto {
    toTableId: number;
}
