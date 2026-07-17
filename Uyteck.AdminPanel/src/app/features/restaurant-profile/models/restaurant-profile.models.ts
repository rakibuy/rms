// ============================================================
// restaurant-profile.models.ts – mirrors backend AppSetting DTOs
// (Restaurant Profile reuses the generic AppSetting infra —
//  category = "Restaurant", one row per Restaurant:<Key>.)
// ============================================================

export interface AppSettingDto {
    id: number;
    settingKey: string;
    settingValue?: string;
    description?: string;
    category?: string;
    isEncrypted: boolean;
    isReadonly: boolean;
    createdAt: string;
    updatedAt?: string;
}

export interface UpsertAppSettingDto {
    settingKey: string;
    settingValue?: string;
    description?: string;
    category?: string;
    isEncrypted: boolean;
    isReadonly: boolean;
}

export interface AppSettingFilterDto {
    search?: string;
    category?: string;
    page: number;
    pageSize: number;
}

/** Restaurant profile fields, one per Restaurant:<Key> AppSetting row. */
export interface RestaurantProfileForm {
    name: string;
    logo: string;
    address: string;
    phone: string;
    email: string;
    website: string;
    taxNumber: string;
    bin: string;
    vat: string;
    currency: string;
    timeZone: string;
    openingHours: string;
}
