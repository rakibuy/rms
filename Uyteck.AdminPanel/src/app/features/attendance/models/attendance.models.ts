// ============================================================
// attendance.models.ts – mirrors backend Attendance DTOs
// ============================================================

export interface AttendanceDto {
    id: number;
    employeeProfileId: number;
    employeeName: string | null;
    employeeCode: string | null;
    date: string;
    checkInTime: string | null;
    checkOutTime: string | null;
    status: string; // AttendanceStatus: PRESENT | ABSENT | LATE | HALF_DAY | ON_LEAVE
    workedHours: number | null;
    overtimeHours: number;
    notes: string | null;
    createdAt: string | null;
    updatedAt: string | null;
}

export interface AttendanceFilterDto {
    employeeProfileId?: number;
    branchId?: number;
    startDate?: string;
    endDate?: string;
    status?: string;
    sortField?: string;
    sortOrder?: number;
    page: number;
    pageSize: number;
}

export interface ManualAttendanceDto {
    employeeProfileId: number;
    date: string;
    status: string;
    checkInTime?: string | null;
    checkOutTime?: string | null;
    notes?: string;
}
