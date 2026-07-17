// ============================================================
// expense-category.models.ts – mirrors backend ExpenseCategory DTOs
// ============================================================

export interface ExpenseCategoryDto {
    id: number;
    name: string;
    description: string | null;
    isActive: boolean;
    createdAt: string | null;
    updatedAt: string | null;
}

export interface CreateExpenseCategoryDto {
    name: string;
    description?: string;
    isActive: boolean;
}
