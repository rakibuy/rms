// ============================================================
// role-permission.models.ts – mirrors backend RoleMenuPermission DTOs
// ============================================================

export interface RoleMenuPermissionDto {
    id: number;
    roleId: number;
    roleName: string;
    menuId: number;
    menuTitle: string;
    permissionType: string;
    grantedAt: string;
    grantedBy: number;
}

export interface RolePermissionsGridDto {
    roleId: number;
    roleName: string;
    menuPermissions: RoleMenuPermissionGridItemDto[];
}

export interface RoleMenuPermissionGridItemDto {
    menuId: number;
    menuTitle: string;
    canCreate: boolean;
    canRead: boolean;
    canUpdate: boolean;
    canDelete: boolean;
    canExport: boolean;
    canImport: boolean;
    canApprove: boolean;
    canAssign: boolean;
    // ── Category grouping (populated by backend) ──
    categoryName?: string;
    menuLevel?: number;
    parentMenuId?: number;
}

export interface SaveRolePermissionsDto {
    roleId: number;
    menuPermissions: MenuPermissionUpdateDto[];
    grantedBy: number;
}

export interface MenuPermissionUpdateDto {
    menuId: number;
    canCreate: boolean;
    canRead: boolean;
    canUpdate: boolean;
    canDelete: boolean;
    canExport: boolean;
    canImport: boolean;
    canApprove: boolean;
    canAssign: boolean;
}
