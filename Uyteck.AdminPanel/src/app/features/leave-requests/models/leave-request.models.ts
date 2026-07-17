// ============================================================
// leave-request.models.ts – mirrors backend LeaveRequest DTOs
// ============================================================

export interface LeaveRequestDto {
    id: number;
    employeeProfileId: number;
    employeeName: string | null;
    employeeCode: string | null;
    leaveType: string; // SICK | CASUAL | ANNUAL | UNPAID | OTHER
    startDate: string;
    endDate: string;
    reason: string | null;
    status: string; // PENDING | APPROVED | REJECTED | CANCELLED
    approvedByUserId: number | null;
    approvedByName: string | null;
    approvedAt: string | null;
    createdAt: string | null;
    updatedAt: string | null;
}

export interface CreateLeaveRequestDto {
    employeeProfileId: number;
    leaveType: string;
    startDate: string;
    endDate: string;
    reason?: string;
}

export interface LeaveRequestFilterDto {
    employeeProfileId?: number;
    status?: string;
    sortField?: string;
    sortOrder?: number;
    page: number;
    pageSize: number;
}

export const LEAVE_TYPES = ['SICK', 'CASUAL', 'ANNUAL', 'UNPAID', 'OTHER'] as const;
