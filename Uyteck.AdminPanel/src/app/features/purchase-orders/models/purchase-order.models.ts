// ============================================================
// purchase-order.models.ts – mirrors backend PurchaseOrder DTOs
// ============================================================

export interface PurchaseOrderItemDto {
    id: number;
    rawMaterialId: number;
    rawMaterialName: string | null;
    unit: string | null;
    quantityOrdered: number;
    quantityReceived: number;
    unitCost: number;
    lineTotal: number;
}

export interface PurchaseOrderDto {
    id: number;
    purchaseOrderNumber: string;
    supplierId: number;
    supplierName: string | null;
    branchId: number;
    branchName: string | null;
    status: string;
    orderDate: string;
    expectedDeliveryDate: string | null;
    totalAmount: number;
    paymentStatus: string;
    paidAmount: number;
    dueAmount: number;
    notes: string | null;
    items: PurchaseOrderItemDto[];
    createdAt: string | null;
    updatedAt: string | null;
}

export interface PurchaseOrderItemInputDto {
    rawMaterialId: number;
    quantityOrdered: number;
    unitCost: number;
}

export interface CreatePurchaseOrderDto {
    supplierId: number;
    branchId: number;
    orderDate: string;
    expectedDeliveryDate?: string | null;
    notes?: string;
    items: PurchaseOrderItemInputDto[];
}

export interface PurchaseOrderFilterDto {
    search?: string;
    branchId?: number | null;
    supplierId?: number | null;
    status?: string | null;
    sortField?: string;
    sortOrder?: number; // 1 = ASC, -1 = DESC
    page: number;
    pageSize: number;
}

export interface ReceiveGoodsItemDto {
    purchaseOrderItemId: number;
    quantityReceived: number;
    expiryDate?: string | null;
}

export interface ReceiveGoodsDto {
    items: ReceiveGoodsItemDto[];
}

export interface RecordPurchasePaymentDto {
    amount: number;
}

export const PURCHASE_ORDER_STATUS_OPTIONS: { label: string; value: string }[] = [
    { label: 'Draft',              value: 'DRAFT' },
    { label: 'Ordered',            value: 'ORDERED' },
    { label: 'Partially Received', value: 'PARTIALLY_RECEIVED' },
    { label: 'Received',           value: 'RECEIVED' },
    { label: 'Cancelled',          value: 'CANCELLED' }
];
