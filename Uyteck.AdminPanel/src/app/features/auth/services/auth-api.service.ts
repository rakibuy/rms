// ============================================================
// auth-api.service.ts – HTTP calls to AuthController
// ============================================================
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { API } from '@/app/core/constants/api-endpoints';
import { ApiResponse } from '@/app/core/models/api-response.model';
import {
    LoginRequestDto, LoginResponseDto,
    RegisterRequestDto,
    ForgotPasswordDto, ResetPasswordDto, ChangePasswordDto,
    RefreshTokenDto,
    TwoFactorSetupDto, TwoFactorEnableDto, TwoFactorDisableDto, TwoFactorVerifyLoginDto,
    ConfirmEmailDto, ResendConfirmationDto
} from '../models/auth.models';

@Injectable({ providedIn: 'root' })
export class AuthApiService {
    private http = inject(HttpClient);
    private base = environment.apiBaseUrl;

    login(dto: LoginRequestDto): Observable<ApiResponse<LoginResponseDto>> {
        return this.http.post<ApiResponse<LoginResponseDto>>(`${this.base}${API.AUTH.LOGIN}`, dto);
    }

    register(dto: RegisterRequestDto): Observable<ApiResponse<LoginResponseDto>> {
        return this.http.post<ApiResponse<LoginResponseDto>>(`${this.base}${API.AUTH.REGISTER}`, dto);
    }

    logout(): Observable<ApiResponse<boolean>> {
        return this.http.post<ApiResponse<boolean>>(`${this.base}${API.AUTH.LOGOUT}`, {});
    }

    // Step 2: sends only { refreshToken } in the body — no JWT header needed
    refreshToken(dto: RefreshTokenDto): Observable<ApiResponse<LoginResponseDto>> {
        return this.http.post<ApiResponse<LoginResponseDto>>(`${this.base}${API.AUTH.REFRESH_TOKEN}`, dto);
    }

    forgotPassword(dto: ForgotPasswordDto): Observable<ApiResponse<boolean>> {
        return this.http.post<ApiResponse<boolean>>(`${this.base}${API.AUTH.FORGOT_PASSWORD}`, dto);
    }

    resetPassword(dto: ResetPasswordDto): Observable<ApiResponse<boolean>> {
        return this.http.post<ApiResponse<boolean>>(`${this.base}${API.AUTH.RESET_PASSWORD}`, dto);
    }

    changePassword(dto: ChangePasswordDto): Observable<ApiResponse<boolean>> {
        return this.http.post<ApiResponse<boolean>>(`${this.base}${API.AUTH.CHANGE_PASSWORD}`, dto);
    }

    confirmEmail(token: string): Observable<ApiResponse<boolean>> {
        return this.http.get<ApiResponse<boolean>>(`${this.base}${API.AUTH.CONFIRM_EMAIL}?token=${encodeURIComponent(token)}`);
    }

    resendConfirmation(dto: ResendConfirmationDto): Observable<ApiResponse<boolean>> {
        return this.http.post<ApiResponse<boolean>>(`${this.base}${API.AUTH.RESEND_CONFIRMATION}`, dto);
    }

    // Step 11: 2FA endpoints
    get2FASetup(): Observable<ApiResponse<TwoFactorSetupDto>> {
        return this.http.get<ApiResponse<TwoFactorSetupDto>>(`${this.base}/api/auth/2fa/setup`);
    }

    enable2FA(dto: TwoFactorEnableDto): Observable<ApiResponse<boolean>> {
        return this.http.post<ApiResponse<boolean>>(`${this.base}/api/auth/2fa/enable`, dto);
    }

    disable2FA(dto: TwoFactorDisableDto): Observable<ApiResponse<boolean>> {
        return this.http.post<ApiResponse<boolean>>(`${this.base}/api/auth/2fa/disable`, dto);
    }

    verify2FALogin(dto: TwoFactorVerifyLoginDto): Observable<ApiResponse<LoginResponseDto>> {
        return this.http.post<ApiResponse<LoginResponseDto>>(`${this.base}/api/auth/2fa/verify-login`, dto);
    }
}
