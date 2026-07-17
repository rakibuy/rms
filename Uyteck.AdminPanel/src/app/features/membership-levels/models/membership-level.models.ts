// ============================================================
// membership-level.models.ts – mirrors backend MembershipLevel DTOs
// ============================================================

export interface MembershipLevelDto {
    id: number;
    name: string;
    minPointsRequired: number;
    discountPercent: number;
    isActive: boolean;
    displayOrder: number;
    createdAt: string | null;
    updatedAt: string | null;
}

export interface CreateMembershipLevelDto {
    name: string;
    minPointsRequired: number;
    discountPercent: number;
    isActive: boolean;
    displayOrder: number;
}
