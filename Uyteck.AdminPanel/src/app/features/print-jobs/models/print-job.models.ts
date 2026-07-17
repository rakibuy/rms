// ============================================================
// print-job.models.ts – mirrors backend PrintJob DTOs
// Read-only audit/queue view — no create/edit. No real printer hardware exists;
// "SENT" here means "successfully queued and logged", not "physically printed".
// ============================================================

export interface PrintJobDto {
    id: number;
    printerId: number | null;
    printerName: string | null;
    documentType: string;
    referenceType: string;
    referenceId: number;
    status: string;
    createdAt: string | null;
}

export interface PrintJobFilterDto {
    branchId?: number | null;
    dateFrom?: string | null;
    dateTo?: string | null;
    sortField?: string;
    sortOrder?: number; // 1 = ASC, -1 = DESC
    page: number;
    pageSize: number;
}
