// ============================================================
// supplier.models.ts – mirrors backend Supplier DTOs
// ============================================================

export interface SupplierDto {
    id: number;
    companyName: string;
    contactPerson: string | null;
    phone: string | null;
    email: string | null;
    address: string | null;
    isActive: boolean;
    createdAt: string | null;
    updatedAt: string | null;
}

export interface CreateSupplierDto {
    companyName: string;
    contactPerson?: string;
    phone?: string;
    email?: string;
    address?: string;
    isActive: boolean;
}

export interface SupplierFilterDto {
    search?: string;
    sortField?: string;
    sortOrder?: number; // 1 = ASC, -1 = DESC
    page: number;
    pageSize: number;
}

export interface SupplierDueDto {
    supplierId: number;
    companyName: string;
    totalDue: number;
}

export interface SupplierPurchaseHistoryItemDto {
    purchaseOrderId: number;
    purchaseOrderNumber: string;
    status: string;
    paymentStatus: string;
    totalAmount: number;
    paidAmount: number;
    orderDate: string;
}
