// ============================================================
// branch.models.ts – mirrors backend Branch DTOs
// ============================================================

export interface BranchDto {
    id: number;
    name: string;
    code: string;
    address: string | null;
    phone: string | null;
    email: string | null;
    managerUserId: number | null;
    managerName: string | null;
    isActive: boolean;
    createdAt: string | null;
    updatedAt: string | null;
}

export interface CreateBranchDto {
    name: string;
    code: string;
    address?: string;
    phone?: string;
    email?: string;
    managerUserId?: number | null;
    isActive: boolean;
}

export interface BranchFilterDto {
    search?: string;
    sortField?: string;
    sortOrder?: number; // 1 = ASC, -1 = DESC
    page: number;
    pageSize: number;
}
