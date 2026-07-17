// ============================================================
// expense.models.ts – mirrors backend Expense DTOs
// ============================================================

export interface ExpenseDto {
    id: number;
    expenseCategoryId: number;
    expenseCategoryName: string | null;
    branchId: number;
    branchName: string | null;
    amount: number;
    description: string | null;
    expenseDate: string;
    status: string; // PENDING | APPROVED | REJECTED
    approvedByUserId: number | null;
    approvedByName: string | null;
    approvedAt: string | null;
    isRecurring: boolean;
    recurrenceFrequency: string | null;
    nextRecurrenceDate: string | null;
    createdByUserId: number;
    createdByName: string | null;
    createdAt: string | null;
    updatedAt: string | null;
}

export interface CreateExpenseDto {
    expenseCategoryId: number;
    branchId: number;
    amount: number;
    description?: string;
    expenseDate: string;
    isRecurring: boolean;
    recurrenceFrequency?: string;
}

export interface UpdateExpenseDto {
    expenseCategoryId: number;
    branchId: number;
    amount: number;
    description?: string;
    expenseDate: string;
    isRecurring: boolean;
    recurrenceFrequency?: string;
}

export interface ExpenseFilterDto {
    branchId?: number;
    expenseCategoryId?: number;
    status?: string;
    dateFrom?: string;
    dateTo?: string;
    sortField?: string;
    sortOrder?: number;
    page: number;
    pageSize: number;
}

export const RECURRENCE_FREQUENCIES = ['DAILY', 'WEEKLY', 'MONTHLY', 'YEARLY'] as const;
