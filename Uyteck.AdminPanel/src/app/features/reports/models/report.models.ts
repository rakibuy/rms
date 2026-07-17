// ============================================================
// report.models.ts – mirrors backend Uyteck.Application.DTOs.Report (ReportDto.cs)
// ============================================================

// ── Sales Report ─────────────────────────────────────────────────────────────

export type SalesGroupBy = 'HOURLY' | 'DAILY' | 'MONTHLY' | 'YEARLY';

export interface SalesBucketDto {
    period: string;
    value: number;
    orderCount: number;
}

export interface TopSellingItemDto {
    menuItemName: string;
    quantitySold: number;
    revenue: number;
}

export interface PeakHourDto {
    hour: number;
    orderCount: number;
}

export interface SalesReportDto {
    groupBy: SalesGroupBy;
    totalSales: number;
    totalOrders: number;
    buckets: SalesBucketDto[];
    topSellingItems: TopSellingItemDto[];
    peakHours: PeakHourDto[];
}

// ── Inventory Report ─────────────────────────────────────────────────────────

export interface RawMaterialDto {
    id: number;
    name: string;
    unit: string;
    currentStock: number;
    reorderLevel: number;
    costPerUnit: number;
    [key: string]: unknown;
}

export interface ExpiringBatchDto {
    rawMaterialId: number;
    rawMaterialName: string;
    expiryDate: string;
    quantity: number;
    [key: string]: unknown;
}

export interface InventoryReportDto {
    totalInventoryValue: number;
    lowStockCount: number;
    outOfStockCount: number;
    expiringSoonCount: number;
    lowStockItems: RawMaterialDto[];
    outOfStockItems: RawMaterialDto[];
    expiringItems: ExpiringBatchDto[];
}

// ── Customer Report ──────────────────────────────────────────────────────────

export interface TopCustomerDto {
    customerId: number;
    name: string;
    phone: string;
    orderCount: number;
    totalSpend: number;
}

export interface CustomerReportDto {
    newCustomers: number;
    returningCustomers: number;
    totalCustomersInPeriod: number;
    topCustomers: TopCustomerDto[];
}

// ── Employee / Attendance Report ─────────────────────────────────────────────

export interface EmployeeAttendanceSummaryDto {
    employeeProfileId: number;
    employeeCode: string;
    employeeName: string;
    presentDays: number;
    absentDays: number;
    lateDays: number;
    halfDays: number;
    onLeaveDays: number;
    totalWorkedHours: number;
    totalOvertimeHours: number;
}

export interface EmployeeReportDto {
    employees: EmployeeAttendanceSummaryDto[];
}

// ── VAT / Tax Report ─────────────────────────────────────────────────────────

export interface VatTaxByDayDto {
    date: string;
    vatAmount: number;
    taxAmount: number;
    serviceChargeAmount: number;
}

export interface VatTaxReportDto {
    totalVat: number;
    totalTax: number;
    totalServiceCharge: number;
    grandTotal: number;
    byDay: VatTaxByDayDto[];
}

// ── Purchase Report ──────────────────────────────────────────────────────────

export interface PurchaseBySupplierDto {
    supplierId: number;
    supplierName: string;
    orderCount: number;
    totalAmount: number;
    paidAmount: number;
}

export interface PurchaseByPeriodDto {
    period: string;
    amount: number;
}

export interface PurchaseReportDto {
    totalPurchaseAmount: number;
    totalPaidAmount: number;
    totalDueAmount: number;
    bySupplier: PurchaseBySupplierDto[];
    byPeriod: PurchaseByPeriodDto[];
}

// ── Kitchen Report ────────────────────────────────────────────────────────────

export interface KitchenStatusCountDto {
    status: string;
    count: number;
}

export interface KitchenPriorityCountDto {
    priority: string;
    count: number;
}

export interface KitchenReportDto {
    byStatus: KitchenStatusCountDto[];
    byPriority: KitchenPriorityCountDto[];
    averagePreparationTimeMinutes: number | null;
    itemsWithPreparationTimeRecorded: number;
    totalItems: number;
    notes: string;
}

// ── Delivery Report ───────────────────────────────────────────────────────────

export interface DeliveryStatusCountDto {
    status: string;
    count: number;
}

export interface DeliveryReportDto {
    byStatus: DeliveryStatusCountDto[];
    averageDeliveryDurationMinutes: number | null;
    deliveriesWithDurationRecorded: number;
    totalDeliveries: number;
    totalDeliveryCharges: number;
}
