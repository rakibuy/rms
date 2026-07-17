// ============================================================
// delivery-staff.models.ts – mirrors backend DeliveryPerson DTOs
// ============================================================

export type DeliveryPersonStatus = 'AVAILABLE' | 'ON_DELIVERY' | 'OFF_DUTY';

export interface DeliveryPersonDto {
    id: number;
    name: string;
    phone: string;
    email: string | null;
    vehicleInfo: string | null;
    userId: number | null;
    currentStatus: DeliveryPersonStatus;
    branchId: number;
    branchName: string | null;
    isActive: boolean;
    createdAt: string | null;
    updatedAt: string | null;
}

export interface CreateDeliveryPersonDto {
    name: string;
    phone: string;
    email?: string;
    vehicleInfo?: string;
    userId?: number | null;
    branchId: number;
    isActive: boolean;
}

export interface DeliveryPersonFilterDto {
    search?: string;
    branchId?: number;
    sortField?: string;
    sortOrder?: number; // 1 = ASC, -1 = DESC
    page: number;
    pageSize: number;
}
