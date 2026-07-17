// ============================================================
// user.models.ts – mirrors backend User DTOs
// ============================================================

export interface UserDto {
    id: number;
    username: string;
    email: string;
    firstName: string;
    lastName: string;
    isActive: boolean;
    isSystem: boolean;
    createdAt: string;
    lastLoginAt: string | null;
    countryCode: string;
    languageCode: string;
    roles: string[];
}

export interface CreateUserDto {
    username: string;
    email: string;
    password: string;
    firstName: string;
    lastName: string;
    countryCode?: string;
    languageCode?: string;
    roleIds: number[];
}

export interface UpdateUserDto {
    email?: string;
    firstName?: string;
    lastName?: string;
    isActive?: boolean;
    countryCode?: string;
    languageCode?: string;
    roleIds?: number[];
}

export interface UserFilterDto {
    search?: string;
    roles?: string[];
    isActive?: boolean;
    page: number;
    pageSize: number;
    sortField?: string;
    sortOrder?: number; // 1 = ASC, -1 = DESC
}

export interface AssignRolesDto {
    roleIds: number[];
}

// Matches backend UserProfileDto — returned by GET /api/user/me
export interface UserProfileDto {
    id:                 number;
    username:           string;
    email:              string;
    firstName:          string | null;
    lastName:           string | null;
    fullName:           string;
    avatarUrl:          string | null;
    phoneNumber:        string | null;
    timezone:           string | null;
    countryCode:        string | null;
    languageCode:       string | null;
    isActive:           boolean;
    isGoogleUser:       boolean;
    isEmailConfirmed:   boolean;
    isTwoFactorEnabled: boolean;
    mustChangePassword: boolean;
    createdAt:          string | null;
    lastLoginAt:        string | null;
    roles:              string[];
}

export interface UpdateMyProfileDto {
    firstName?:   string;
    lastName?:    string;
    avatarUrl?:   string;
    phoneNumber?: string;
    timezone?:    string;
    countryCode?: string;
    languageCode?:string;
}
