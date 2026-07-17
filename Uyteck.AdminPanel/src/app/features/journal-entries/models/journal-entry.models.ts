// ============================================================
// journal-entry.models.ts – mirrors backend JournalEntry DTOs
// ============================================================

export interface JournalEntryDto {
    id: number;
    entryDate: string;
    description: string;
    debitAccountName: string;
    creditAccountName: string;
    amount: number;
    referenceType: string | null;
    referenceId: number | null;
    createdByUserId: number;
    createdByName: string | null;
    createdAt: string | null;
}

export interface CreateJournalEntryDto {
    entryDate: string;
    description: string;
    debitAccountName: string;
    creditAccountName: string;
    amount: number;
    referenceType?: string;
    referenceId?: number;
}

export interface JournalEntryFilterDto {
    dateFrom?: string;
    dateTo?: string;
    sortField?: string;
    sortOrder?: number;
    page: number;
    pageSize: number;
}

export interface TrialBalanceRowDto {
    accountName: string;
    totalDebit: number;
    totalCredit: number;
}

export interface TrialBalanceDto {
    rows: TrialBalanceRowDto[];
    grandTotalDebit: number;
    grandTotalCredit: number;
    isBalanced: boolean;
}
