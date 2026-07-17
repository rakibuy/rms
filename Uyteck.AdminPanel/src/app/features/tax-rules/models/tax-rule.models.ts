// ============================================================
// tax-rule.models.ts – mirrors backend TaxRule DTOs
// ============================================================

export interface TaxRuleDto {
    id: number;
    name: string;
    ruleType: string;
    ratePercent: number;
    branchId: number | null;
    branchName: string | null;
    isDefault: boolean;
    isActive: boolean;
    createdAt: string | null;
    updatedAt: string | null;
}

export interface CreateTaxRuleDto {
    name: string;
    ruleType: string;
    ratePercent: number;
    branchId?: number | null;
    isDefault: boolean;
    isActive: boolean;
}

export interface ComputeTaxDto {
    branchId?: number | null;
    subtotal: number;
    ruleIds: number[];
}

export interface ComputeTaxResultItemDto {
    ruleId: number;
    name: string;
    ruleType: string;
    ratePercent: number;
    amount: number;
}

export interface ComputeTaxResultDto {
    items: ComputeTaxResultItemDto[];
    subtotal: number;
    grandTotalTax: number;
}

export const TAX_RULE_TYPES = ['VAT', 'SERVICE_CHARGE', 'GST', 'OTHER'] as const;
