// ============================================================
// coupon.models.ts – mirrors backend Coupon DTOs
// ============================================================

export type DiscountTypeValue = 'PERCENT' | 'FIXED';
export type PromotionTypeValue = 'STANDARD' | 'BOGO' | 'HAPPY_HOUR' | 'FESTIVAL';

export interface CouponDto {
    id: number;
    code: string;
    description: string | null;
    discountType: DiscountTypeValue;
    discountValue: number;
    minOrderAmount: number | null;
    maxDiscountAmount: number | null;
    startDate: string;
    endDate: string;
    usageLimit: number | null;
    usageLimitPerCustomer: number | null;
    usedCount: number;
    promotionType: PromotionTypeValue;
    branchId: number | null;
    branchName: string | null;
    isActive: boolean;
    createdAt: string | null;
    updatedAt: string | null;
}

export interface CreateCouponDto {
    code: string;
    description?: string;
    discountType: DiscountTypeValue;
    discountValue: number;
    minOrderAmount?: number | null;
    maxDiscountAmount?: number | null;
    startDate: string;
    endDate: string;
    usageLimit?: number | null;
    usageLimitPerCustomer?: number | null;
    promotionType: PromotionTypeValue;
    branchId?: number | null;
    isActive: boolean;
}

export interface CouponFilterDto {
    search?: string;
    sortField?: string;
    sortOrder?: number; // 1 = ASC, -1 = DESC
    page: number;
    pageSize: number;
}

export interface ValidateCouponDto {
    code: string;
    branchId?: number | null;
    subTotal: number;
    customerId?: number | null;
}

export interface CouponValidationResultDto {
    isValid: boolean;
    message: string;
    discountAmount: number;
    coupon: CouponDto | null;
    needsManualVerification: boolean;
}
