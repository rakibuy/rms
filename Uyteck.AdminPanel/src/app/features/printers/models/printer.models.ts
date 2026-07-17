// ============================================================
// printer.models.ts – mirrors backend Printer DTOs
// ============================================================

export interface PrinterDto {
    id: number;
    name: string;
    printerType: string;
    connectionInfo: string | null;
    branchId: number;
    branchName: string | null;
    isDefault: boolean;
    isActive: boolean;
    createdAt: string | null;
    updatedAt: string | null;
}

export interface CreatePrinterDto {
    name: string;
    printerType: string;
    connectionInfo?: string;
    branchId: number;
    isDefault: boolean;
    isActive: boolean;
}

export interface PrinterFilterDto {
    search?: string;
    branchId?: number | null;
    printerType?: string | null;
    sortField?: string;
    sortOrder?: number; // 1 = ASC, -1 = DESC
    page: number;
    pageSize: number;
}

export const PRINTER_TYPE_OPTIONS: { label: string; value: string }[] = [
    { label: 'Thermal',   value: 'THERMAL' },
    { label: 'Kitchen',   value: 'KITCHEN' },
    { label: 'Invoice',   value: 'INVOICE' },
    { label: 'Bluetooth', value: 'BLUETOOTH' },
    { label: 'Network',   value: 'NETWORK' }
];
