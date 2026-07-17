// ============================================================
// ip-restriction.models.ts – mirrors backend IpRestrictionRule DTOs
// ============================================================

export interface IpRestrictionRuleDto {
    id: number;
    ipAddressOrCidr: string;
    isAllowed: boolean;
    description: string | null;
    isActive: boolean;
    createdAt: string | null;
    updatedAt: string | null;
}

export interface CreateIpRestrictionRuleDto {
    ipAddressOrCidr: string;
    isAllowed: boolean;
    description?: string | null;
    isActive: boolean;
}

export interface IpRestrictionRuleFilterDto {
    search?: string;
    isAllowed?: boolean | null;
    sortField?: string;
    sortOrder?: number; // 1 = ASC, -1 = DESC
    page: number;
    pageSize: number;
}
