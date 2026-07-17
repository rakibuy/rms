// ============================================================
// delivery.models.ts – mirrors backend Delivery DTOs
// ============================================================

export type DeliveryStatus = 'PENDING' | 'ASSIGNED' | 'PICKED_UP' | 'ON_THE_WAY' | 'DELIVERED' | 'FAILED';

export interface DeliveryDto {
    id: number;
    orderId: number;
    orderNumber: string | null;
    deliveryPersonId: number | null;
    deliveryPersonName: string | null;
    deliveryPersonPhone: string | null;
    status: DeliveryStatus;
    deliveryAddress: string;
    latitude: number | null;
    longitude: number | null;
    lastLocationUpdatedAt: string | null;
    deliveryCharge: number;
    proofOfDeliveryImageUrl: string | null;
    proofOfDeliveryNotes: string | null;
    failureReason: string | null;
    assignedAt: string | null;
    pickedUpAt: string | null;
    deliveredAt: string | null;
    createdAt: string | null;
    updatedAt: string | null;
}

export interface DeliveryFilterDto {
    search?: string;
    branchId?: number;
    status?: string;
    sortField?: string;
    sortOrder?: number; // 1 = ASC, -1 = DESC
    page: number;
    pageSize: number;
}

export interface AssignDeliveryDto {
    deliveryPersonId: number;
}

export interface UpdateDeliveryLocationDto {
    latitude: number;
    longitude: number;
}

export interface MarkDeliveredDto {
    proofOfDeliveryImageUrl?: string;
    proofOfDeliveryNotes?: string;
}

export interface MarkFailedDto {
    failureReason: string;
}
