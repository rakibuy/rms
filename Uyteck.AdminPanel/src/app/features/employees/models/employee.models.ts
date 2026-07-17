// ============================================================
// employee.models.ts – mirrors backend EmployeeProfile DTOs
// ============================================================

export interface EmployeeProfileDto {
    id: number;
    userId: number;
    userFullName: string | null;
    username: string | null;
    email: string | null;
    employeeCode: string;
    joiningDate: string;
    designation: string;
    basicSalary: number;
    hourlyRate: number | null;
    branchId: number;
    branchName: string | null;
    emergencyContactName: string | null;
    emergencyContactPhone: string | null;
    isActive: boolean;
    createdAt: string | null;
    updatedAt: string | null;
}

export interface CreateEmployeeProfileDto {
    userId: number;
    joiningDate: string;
    designation: string;
    basicSalary: number;
    hourlyRate?: number | null;
    branchId: number;
    emergencyContactName?: string;
    emergencyContactPhone?: string;
    isActive: boolean;
}

export interface UpdateEmployeeProfileDto {
    joiningDate: string;
    designation: string;
    basicSalary: number;
    hourlyRate?: number | null;
    branchId: number;
    emergencyContactName?: string;
    emergencyContactPhone?: string;
    isActive: boolean;
}

export interface EmployeeProfileFilterDto {
    search?: string;
    branchId?: number;
    sortField?: string;
    sortOrder?: number; // 1 = ASC, -1 = DESC
    page: number;
    pageSize: number;
}
