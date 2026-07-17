// ============================================================
// dashboard.models.ts – mirrors backend Uyteck.Application.DTOs.Dashboard (DashboardSummaryDto.cs)
// ============================================================
import { SalesBucketDto, TopSellingItemDto, PeakHourDto } from '@/app/features/reports/models/report.models';

export interface DashboardSalesDto {
    today: number;
    yesterday: number;
    thisWeek: number;
    thisMonth: number;
    thisYear: number;
    growthVsYesterdayPercent: number | null;
}

export interface OrderStatusCountDto {
    status: string;
    count: number;
}

export interface DashboardOrdersDto {
    totalToday: number;
    byStatus: OrderStatusCountDto[];
}

export interface DashboardCustomersDto {
    newToday: number;
    returningToday: number;
    newThisMonth: number;
    returningThisMonth: number;
}

export interface DashboardInventoryDto {
    lowStockCount: number;
    outOfStockCount: number;
    expiringSoonCount: number;
}

export interface PaymentMethodTotalDto {
    paymentMethod: string;
    amount: number;
}

export interface DashboardFinanceDto {
    cashToday: number;
    cardToday: number;
    mobileBankingToday: number;
    dueAmount: number;
    todayExpenses: number;
    todayEstimatedProfit: number;
    paymentBreakdownToday: PaymentMethodTotalDto[];
}

export interface DashboardStaffDto {
    presentToday: number;
    absentToday: number;
    activeShiftsToday: number;
    totalActiveEmployees: number;
}

export interface MonthlyGrowthDto {
    period: string;
    sales: number;
    growthPercent: number | null;
}

export interface DashboardSummaryDto {
    sales: DashboardSalesDto;
    orders: DashboardOrdersDto;
    customers: DashboardCustomersDto;
    inventory: DashboardInventoryDto;
    finance: DashboardFinanceDto;
    staff: DashboardStaffDto;
    salesTrend7Days: SalesBucketDto[];
    revenueTrend12Months: SalesBucketDto[];
    topSellingItems: TopSellingItemDto[];
    peakHours: PeakHourDto[];
    monthlyGrowth: MonthlyGrowthDto[];
}

// Multi-Branch Rollout (Phase 12) — per-branch KPI comparison, folded into the Dashboard page
// rather than a separate menu item since it's a natural extension of the existing summary view.
export interface BranchComparisonRowDto {
    branchId: number;
    branchName: string;
    salesToday: number;
    salesThisMonth: number;
    ordersToday: number;
    staffPresentToday: number;
}
