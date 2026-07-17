// ============================================================
// role.models.ts – mirrors backend Role DTOs
// ============================================================

export interface RoleDto {
    id: number;
    name: string;
    description: string;
    parentRoleId: number | null;
    hierarchyLevel: number;
    isSystem: boolean;
    permissions: string[];
}

export interface CreateRoleDto {
    name: string;
    description: string;
    parentRoleId?: number | null;
}

export interface UpdateRoleDto {
    name: string;
    description: string;
    parentRoleId?: number | null;
}
