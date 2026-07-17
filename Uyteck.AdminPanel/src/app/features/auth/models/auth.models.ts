// ============================================================
// auth.models.ts  – mirrors backend Auth DTOs
// ============================================================

export interface LoginRequestDto {
    usernameOrEmail: string;
    password: string;
    rememberMe: boolean;
}

export interface LoginResponseDto {
    userId: number;
    username: string;
    email: string;
    token: string;
    refreshToken: string;
    expiresAt: string;
    refreshTokenExpiresAt: string;
    countryCode: string;
    languageCode: string;
    roles: string[];
    permissions: string[];
    menuPermissions: MenuPermissionDto[];
    // Step 11: 2FA
    requiresTwoFactor: boolean;
    twoFactorToken: string | null;
    // Step 12: force password change
    mustChangePassword: boolean;
}

export interface MenuPermissionDto {
    menuId: number;
    menuTitle: string;
    menuUrl: string;
    menuIcon: string;
    permissions: string[];
}

export interface RegisterRequestDto {
    username: string;
    email: string;
    password: string;
    confirmPassword: string;
    firstName: string;
    lastName: string;
    countryCode?: string;
    languageCode?: string;
}

export interface ForgotPasswordDto {
    email: string;
}

export interface ResetPasswordDto {
    token: string;
    newPassword: string;
}

export interface ChangePasswordDto {
    currentPassword: string;
    newPassword: string;
}

// Step 2: only refresh token is sent in the body
export interface RefreshTokenDto {
    refreshToken: string;
}

// Step 11: 2FA DTOs
export interface TwoFactorSetupDto {
    secret: string;
    qrCodeUri: string;
}

export interface TwoFactorEnableDto {
    code: string;
}

export interface TwoFactorDisableDto {
    password: string;
}

export interface TwoFactorVerifyLoginDto {
    twoFactorToken: string;
    code: string;
    rememberMe: boolean;
}

export interface ConfirmEmailDto {
    token: string;
}

export interface ResendConfirmationDto {
    email: string;
}
