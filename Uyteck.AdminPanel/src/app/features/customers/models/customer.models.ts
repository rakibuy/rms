// ============================================================
// customer.models.ts – mirrors backend Customer DTOs
// ============================================================

export interface CustomerDto {
    id: number;
    name: string;
    phone: string;
    email: string | null;
    address: string | null;
    birthday: string | null;
    anniversary: string | null;
    loyaltyPoints: number;
    walletBalance: number;
    membershipLevelId: number | null;
    membershipLevelName: string | null;
    referredByCustomerId: number | null;
    referredByCustomerName: string | null;
    isActive: boolean;
    createdAt: string | null;
    updatedAt: string | null;
}

export interface CreateCustomerDto {
    name: string;
    phone: string;
    email?: string;
    address?: string;
    birthday?: string | null;
    anniversary?: string | null;
    membershipLevelId?: number | null;
    referredByCustomerId?: number | null;
    isActive: boolean;
}

export interface CustomerFilterDto {
    search?: string;
    sortField?: string;
    sortOrder?: number; // 1 = ASC, -1 = DESC
    page: number;
    pageSize: number;
}

export interface TopUpWalletDto {
    amount: number;
}

export interface RedeemPointsDto {
    points: number;
}

export interface RedeemPointsResultDto {
    success: boolean;
    message: string;
    discountAmount: number;
    remainingPoints: number;
}

export interface CustomerOrderHistoryItemDto {
    orderId: number;
    orderNumber: string;
    status: string;
    paymentStatus: string;
    totalAmount: number;
    createdAt: string | null;
}

export interface CustomerFavoriteItemDto {
    menuItemId: number;
    menuItemName: string;
    timesOrdered: number;
    totalQuantity: number;
}
