// ============================================================
// stock-transfer.models.ts – mirrors backend StockTransfer DTOs
// ============================================================

export interface StockTransferDto {
    id: number;
    fromBranchId: number;
    fromBranchName: string | null;
    toBranchId: number;
    toBranchName: string | null;
    fromRawMaterialId: number;
    rawMaterialName: string | null;
    unit: string | null;
    quantity: number;
    status: string;
    requestedByUserId: number;
    requestedByUserName: string | null;
    approvedByUserId: number | null;
    approvedByUserName: string | null;
    transferDate: string;
    receivedDate: string | null;
    notes: string | null;
    createdAt: string | null;
    updatedAt: string | null;
}

export interface CreateStockTransferDto {
    fromBranchId: number;
    toBranchId: number;
    fromRawMaterialId: number;
    quantity: number;
    notes?: string;
}

export interface StockTransferFilterDto {
    branchId?: number | null;
    status?: string | null;
    sortField?: string;
    sortOrder?: number; // 1 = ASC, -1 = DESC
    page: number;
    pageSize: number;
}

export const STOCK_TRANSFER_STATUS_OPTIONS: { label: string; value: string }[] = [
    { label: 'Pending',     value: 'PENDING' },
    { label: 'Approved',    value: 'APPROVED' },
    { label: 'In Transit',  value: 'IN_TRANSIT' },
    { label: 'Received',    value: 'RECEIVED' },
    { label: 'Cancelled',   value: 'CANCELLED' }
];
