// ============================================================
// shift.models.ts – mirrors backend Shift / ShiftAssignment DTOs
// ============================================================

export interface ShiftDto {
    id: number;
    name: string;
    startTime: string; // TimeSpan serialized as "HH:mm:ss"
    endTime: string;
    branchId: number | null;
    branchName: string | null;
    isActive: boolean;
    createdAt: string | null;
    updatedAt: string | null;
}

export interface CreateShiftDto {
    name: string;
    startTime: string;
    endTime: string;
    branchId?: number | null;
    isActive: boolean;
}

export interface ShiftAssignmentDto {
    id: number;
    employeeProfileId: number;
    employeeName: string | null;
    employeeCode: string | null;
    shiftId: number;
    shiftName: string | null;
    shiftStartTime: string | null;
    shiftEndTime: string | null;
    date: string;
    createdAt: string | null;
}

export interface CreateShiftAssignmentDto {
    employeeProfileId: number;
    shiftId: number;
    date: string;
}

export interface ShiftAssignmentFilterDto {
    employeeProfileId?: number;
    shiftId?: number;
    startDate?: string;
    endDate?: string;
}
