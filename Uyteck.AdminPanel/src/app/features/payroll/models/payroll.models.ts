// ============================================================
// payroll.models.ts – mirrors backend Payroll DTOs
// ============================================================

export interface PayrollDto {
    id: number;
    employeeProfileId: number;
    employeeName: string | null;
    employeeCode: string | null;
    periodMonth: number;
    periodYear: number;
    basicSalary: number;
    overtimeAmount: number;
    deductions: number;
    bonus: number;
    netSalary: number;
    status: string; // DRAFT | APPROVED | PAID
    paidAt: string | null;
    createdAt: string | null;
    updatedAt: string | null;
}

export interface GeneratePayrollDto {
    month: number;
    year: number;
    branchId?: number | null;
}

export interface GeneratePayrollResultDto {
    generatedCount: number;
    skippedCount: number;
    payrolls: PayrollDto[];
}

export interface PayrollFilterDto {
    employeeProfileId?: number;
    branchId?: number;
    periodMonth?: number;
    periodYear?: number;
    status?: string;
    sortField?: string;
    sortOrder?: number;
    page: number;
    pageSize: number;
}

export interface AdjustPayrollDto {
    deductions: number;
    bonus: number;
}
