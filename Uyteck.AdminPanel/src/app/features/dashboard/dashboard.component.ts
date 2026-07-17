// ============================================================
// dashboard.component.ts – Phase 10 revamp
// Real KPI widgets fed by GET /api/dashboard/summary: stat cards for
// sales/orders/customers/inventory/finance/staff plus tabular presentations
// of the chart-ready arrays (SalesTrend7Days, RevenueTrend12Months,
// TopSellingItems, PeakHours, MonthlyGrowth).
//
// Note: chart.js is a package dependency but is not wired into any component
// anywhere in this codebase yet (no ng2-charts, no existing <canvas> usage to
// mirror) — per project convention of following an existing pattern rather
// than inventing one, this revamp uses a clean stat-card + table presentation
// instead of introducing net-new charting wiring.
// ============================================================
import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { SelectModule } from 'primeng/select';
import { TagModule } from 'primeng/tag';
import { DashboardService } from './services/dashboard.service';
import { DashboardSummaryDto, BranchComparisonRowDto } from './models/dashboard.models';
import { BranchService } from '@/app/features/branches/services/branch.service';
import { BranchDto } from '@/app/features/branches/models/branch.models';
import { AuthService } from '@/app/core/services/auth.service';
import { ToastService } from '@/app/core/services/toast.service';

interface KpiCard {
    label: string;
    value: string;
    icon: string;
    accentClass: string;
    sub?: string;
}

@Component({
    selector: 'app-dashboard',
    standalone: true,
    imports: [CommonModule, FormsModule, RouterModule, ButtonModule, SelectModule, TagModule],
    template: `
        <div class="flex flex-col gap-6">

            <!-- Welcome Banner + Branch filter -->
            <div class="card p-6"
                 style="background: linear-gradient(135deg, var(--p-primary-500), var(--p-primary-700)); border-radius: var(--content-border-radius);">
                <div class="flex items-center justify-between flex-wrap gap-4">
                    <div>
                        <h1 class="text-2xl font-bold text-white m-0">
                            Welcome back, {{ username() }}!
                        </h1>
                        <p class="text-white opacity-80 mt-1 mb-0">
                            Here's a live overview of your restaurant's performance.
                        </p>
                    </div>
                    <div class="flex items-center gap-3">
                        <p-select
                            [(ngModel)]="branchId"
                            [options]="branchOptions()"
                            optionLabel="name"
                            optionValue="id"
                            placeholder="All Branches"
                            [showClear]="true"
                            [filter]="true"
                            filterBy="name"
                            styleClass="w-56"
                            (onChange)="load()"
                        />
                        <p-button icon="pi pi-refresh" [rounded]="true" [text]="true" severity="contrast"
                                  styleClass="!text-white" [loading]="loading()" (onClick)="load()" />
                    </div>
                </div>
            </div>

            @if (summary(); as s) {

                <!-- Sales KPIs -->
                <div>
                    <h3 class="text-base font-semibold mb-3 m-0">Sales</h3>
                    <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4">
                        @for (card of salesCards(s); track card.label) {
                            <div class="card p-4">
                                <div class="flex items-center gap-3">
                                    <div class="flex-shrink-0 w-11 h-11 rounded-xl flex items-center justify-center bg-primary-50 dark:bg-primary-500/10">
                                        <i [class]="card.icon + ' text-xl text-primary'"></i>
                                    </div>
                                    <div>
                                        <p class="text-muted-color text-xs m-0">{{ card.label }}</p>
                                        <p class="text-lg font-semibold m-0">{{ card.value }}</p>
                                        @if (card.sub) {
                                            <p class="text-xs m-0" [class]="card.accentClass">{{ card.sub }}</p>
                                        }
                                    </div>
                                </div>
                            </div>
                        }
                    </div>
                </div>

                <!-- Orders / Customers / Staff KPIs -->
                <div class="grid grid-cols-1 lg:grid-cols-3 gap-4">

                    <!-- Orders -->
                    <div class="card p-4">
                        <h4 class="text-sm font-semibold text-muted-color mb-3">Orders Today</h4>
                        <p class="text-2xl font-bold m-0 mb-3">{{ s.orders.totalToday }}</p>
                        <div class="flex flex-col gap-2">
                            @for (row of s.orders.byStatus; track row.status) {
                                <div class="flex items-center justify-between text-sm">
                                    <span class="text-muted-color">{{ row.status }}</span>
                                    <p-tag [value]="row.count.toString()" severity="info" />
                                </div>
                            }
                            @if (!s.orders.byStatus.length) {
                                <p class="text-sm text-muted-color m-0">No orders today.</p>
                            }
                        </div>
                    </div>

                    <!-- Customers -->
                    <div class="card p-4">
                        <h4 class="text-sm font-semibold text-muted-color mb-3">Customers</h4>
                        <div class="grid grid-cols-2 gap-3 text-sm">
                            <div><span class="text-muted-color block">New Today</span><span class="text-lg font-semibold">{{ s.customers.newToday }}</span></div>
                            <div><span class="text-muted-color block">Returning Today</span><span class="text-lg font-semibold">{{ s.customers.returningToday }}</span></div>
                            <div><span class="text-muted-color block">New This Month</span><span class="text-lg font-semibold">{{ s.customers.newThisMonth }}</span></div>
                            <div><span class="text-muted-color block">Returning This Month</span><span class="text-lg font-semibold">{{ s.customers.returningThisMonth }}</span></div>
                        </div>
                    </div>

                    <!-- Staff -->
                    <div class="card p-4">
                        <h4 class="text-sm font-semibold text-muted-color mb-3">Staff Today</h4>
                        <div class="grid grid-cols-2 gap-3 text-sm">
                            <div><span class="text-muted-color block">Present</span><span class="text-lg font-semibold">{{ s.staff.presentToday }}</span></div>
                            <div><span class="text-muted-color block">Absent</span><span class="text-lg font-semibold">{{ s.staff.absentToday }}</span></div>
                            <div><span class="text-muted-color block">Active Shifts</span><span class="text-lg font-semibold">{{ s.staff.activeShiftsToday }}</span></div>
                            <div><span class="text-muted-color block">Total Active Employees</span><span class="text-lg font-semibold">{{ s.staff.totalActiveEmployees }}</span></div>
                        </div>
                    </div>
                </div>

                <!-- Inventory / Finance -->
                <div class="grid grid-cols-1 lg:grid-cols-3 gap-4">

                    <!-- Inventory -->
                    <div class="card p-4">
                        <h4 class="text-sm font-semibold text-muted-color mb-3">Inventory Alerts</h4>
                        <div class="flex flex-col gap-2 text-sm">
                            <div class="flex items-center justify-between">
                                <span class="text-muted-color">Low Stock</span>
                                <p-tag [value]="s.inventory.lowStockCount.toString()" [severity]="s.inventory.lowStockCount > 0 ? 'warn' : 'success'" />
                            </div>
                            <div class="flex items-center justify-between">
                                <span class="text-muted-color">Out of Stock</span>
                                <p-tag [value]="s.inventory.outOfStockCount.toString()" [severity]="s.inventory.outOfStockCount > 0 ? 'danger' : 'success'" />
                            </div>
                            <div class="flex items-center justify-between">
                                <span class="text-muted-color">Expiring Soon</span>
                                <p-tag [value]="s.inventory.expiringSoonCount.toString()" [severity]="s.inventory.expiringSoonCount > 0 ? 'warn' : 'success'" />
                            </div>
                        </div>
                        <p-button label="View Inventory Report" [text]="true" size="small" icon="pi pi-arrow-right" iconPos="right"
                                  styleClass="p-0 mt-3" routerLink="/reports/inventory" />
                    </div>

                    <!-- Finance -->
                    <div class="card p-4 lg:col-span-2">
                        <h4 class="text-sm font-semibold text-muted-color mb-3">Finance Today</h4>
                        <div class="grid grid-cols-2 sm:grid-cols-3 gap-3 text-sm mb-3">
                            <div><span class="text-muted-color block">Cash</span><span class="font-semibold">{{ s.finance.cashToday | number:'1.2-2' }}</span></div>
                            <div><span class="text-muted-color block">Card</span><span class="font-semibold">{{ s.finance.cardToday | number:'1.2-2' }}</span></div>
                            <div><span class="text-muted-color block">Mobile Banking</span><span class="font-semibold">{{ s.finance.mobileBankingToday | number:'1.2-2' }}</span></div>
                            <div><span class="text-muted-color block">Due</span><span class="font-semibold">{{ s.finance.dueAmount | number:'1.2-2' }}</span></div>
                            <div><span class="text-muted-color block">Expenses</span><span class="font-semibold">{{ s.finance.todayExpenses | number:'1.2-2' }}</span></div>
                            <div>
                                <span class="text-muted-color block">Estimated Profit</span>
                                <span class="font-semibold" [class]="s.finance.todayEstimatedProfit >= 0 ? 'text-primary' : 'text-red-500'">
                                    {{ s.finance.todayEstimatedProfit | number:'1.2-2' }}
                                </span>
                            </div>
                        </div>
                        @if (s.finance.paymentBreakdownToday.length) {
                            <table class="w-full text-sm">
                                <thead>
                                    <tr class="border-b border-surface-200 dark:border-surface-700">
                                        <th class="text-left py-2 px-2 text-muted-color font-medium">Payment Method</th>
                                        <th class="text-right py-2 px-2 text-muted-color font-medium">Amount</th>
                                    </tr>
                                </thead>
                                <tbody>
                                    @for (row of s.finance.paymentBreakdownToday; track row.paymentMethod) {
                                        <tr class="border-b border-surface-100 dark:border-surface-800">
                                            <td class="py-2 px-2">{{ row.paymentMethod }}</td>
                                            <td class="py-2 px-2 text-right">{{ row.amount | number:'1.2-2' }}</td>
                                        </tr>
                                    }
                                </tbody>
                            </table>
                        }
                    </div>
                </div>

                <!-- Trends -->
                <div class="grid grid-cols-1 lg:grid-cols-2 gap-4">

                    <!-- Sales Trend (7 days) -->
                    <div class="card p-4">
                        <h4 class="text-sm font-semibold text-muted-color mb-3">Sales Trend (Last 7 Days)</h4>
                        <table class="w-full text-sm">
                            <thead>
                                <tr class="border-b border-surface-200 dark:border-surface-700">
                                    <th class="text-left py-2 px-2 text-muted-color font-medium">Date</th>
                                    <th class="text-right py-2 px-2 text-muted-color font-medium">Sales</th>
                                    <th class="text-right py-2 px-2 text-muted-color font-medium">Orders</th>
                                </tr>
                            </thead>
                            <tbody>
                                @for (row of s.salesTrend7Days; track row.period) {
                                    <tr class="border-b border-surface-100 dark:border-surface-800">
                                        <td class="py-2 px-2">{{ row.period }}</td>
                                        <td class="py-2 px-2 text-right">{{ row.value | number:'1.2-2' }}</td>
                                        <td class="py-2 px-2 text-right">{{ row.orderCount }}</td>
                                    </tr>
                                }
                                @if (!s.salesTrend7Days.length) {
                                    <tr><td colspan="3" class="py-4 text-center text-muted-color">No data.</td></tr>
                                }
                            </tbody>
                        </table>
                    </div>

                    <!-- Revenue Trend (12 months) with Monthly Growth -->
                    <div class="card p-4">
                        <h4 class="text-sm font-semibold text-muted-color mb-3">Revenue Trend (Last 12 Months)</h4>
                        <table class="w-full text-sm">
                            <thead>
                                <tr class="border-b border-surface-200 dark:border-surface-700">
                                    <th class="text-left py-2 px-2 text-muted-color font-medium">Month</th>
                                    <th class="text-right py-2 px-2 text-muted-color font-medium">Revenue</th>
                                    <th class="text-right py-2 px-2 text-muted-color font-medium">Growth %</th>
                                </tr>
                            </thead>
                            <tbody>
                                @for (row of s.monthlyGrowth; track row.period) {
                                    <tr class="border-b border-surface-100 dark:border-surface-800">
                                        <td class="py-2 px-2">{{ row.period }}</td>
                                        <td class="py-2 px-2 text-right">{{ row.sales | number:'1.2-2' }}</td>
                                        <td class="py-2 px-2 text-right" [class]="growthClass(row.growthPercent)">
                                            {{ row.growthPercent != null ? (row.growthPercent | number:'1.1-1') + '%' : 'N/A' }}
                                        </td>
                                    </tr>
                                }
                                @if (!s.monthlyGrowth.length) {
                                    <tr><td colspan="3" class="py-4 text-center text-muted-color">No data.</td></tr>
                                }
                            </tbody>
                        </table>
                    </div>
                </div>

                <!-- Top Selling Items / Peak Hours -->
                <div class="grid grid-cols-1 lg:grid-cols-2 gap-4">

                    <div class="card p-4">
                        <h4 class="text-sm font-semibold text-muted-color mb-3">Top Selling Items (This Month)</h4>
                        <table class="w-full text-sm">
                            <thead>
                                <tr class="border-b border-surface-200 dark:border-surface-700">
                                    <th class="text-left py-2 px-2 text-muted-color font-medium">Item</th>
                                    <th class="text-right py-2 px-2 text-muted-color font-medium">Qty Sold</th>
                                    <th class="text-right py-2 px-2 text-muted-color font-medium">Revenue</th>
                                </tr>
                            </thead>
                            <tbody>
                                @for (row of s.topSellingItems; track row.menuItemName) {
                                    <tr class="border-b border-surface-100 dark:border-surface-800">
                                        <td class="py-2 px-2">{{ row.menuItemName }}</td>
                                        <td class="py-2 px-2 text-right">{{ row.quantitySold }}</td>
                                        <td class="py-2 px-2 text-right">{{ row.revenue | number:'1.2-2' }}</td>
                                    </tr>
                                }
                                @if (!s.topSellingItems.length) {
                                    <tr><td colspan="3" class="py-4 text-center text-muted-color">No data.</td></tr>
                                }
                            </tbody>
                        </table>
                    </div>

                    <div class="card p-4">
                        <h4 class="text-sm font-semibold text-muted-color mb-3">Peak Hours (Last 30 Days)</h4>
                        <table class="w-full text-sm">
                            <thead>
                                <tr class="border-b border-surface-200 dark:border-surface-700">
                                    <th class="text-left py-2 px-2 text-muted-color font-medium">Hour</th>
                                    <th class="text-right py-2 px-2 text-muted-color font-medium">Orders</th>
                                </tr>
                            </thead>
                            <tbody>
                                @for (row of s.peakHours; track row.hour) {
                                    <tr class="border-b border-surface-100 dark:border-surface-800">
                                        <td class="py-2 px-2">{{ row.hour }}:00</td>
                                        <td class="py-2 px-2 text-right">{{ row.orderCount }}</td>
                                    </tr>
                                }
                                @if (!s.peakHours.length) {
                                    <tr><td colspan="2" class="py-4 text-center text-muted-color">No data.</td></tr>
                                }
                            </tbody>
                        </table>
                    </div>
                </div>

                <!-- Branch Comparison (Multi-Branch Rollout) -->
                @if (branchComparison().length > 1) {
                    <div class="card p-4">
                        <h4 class="text-sm font-semibold text-muted-color mb-3">Branch Comparison</h4>
                        <table class="w-full text-sm">
                            <thead>
                                <tr class="border-b border-surface-200 dark:border-surface-700">
                                    <th class="text-left py-2 px-2 text-muted-color font-medium">Branch</th>
                                    <th class="text-right py-2 px-2 text-muted-color font-medium">Sales Today</th>
                                    <th class="text-right py-2 px-2 text-muted-color font-medium">Sales This Month</th>
                                    <th class="text-right py-2 px-2 text-muted-color font-medium">Orders Today</th>
                                    <th class="text-right py-2 px-2 text-muted-color font-medium">Staff Present</th>
                                </tr>
                            </thead>
                            <tbody>
                                @for (row of branchComparison(); track row.branchId) {
                                    <tr class="border-b border-surface-100 dark:border-surface-800">
                                        <td class="py-2 px-2 font-medium">{{ row.branchName }}</td>
                                        <td class="py-2 px-2 text-right">{{ row.salesToday | number:'1.2-2' }}</td>
                                        <td class="py-2 px-2 text-right">{{ row.salesThisMonth | number:'1.2-2' }}</td>
                                        <td class="py-2 px-2 text-right">{{ row.ordersToday }}</td>
                                        <td class="py-2 px-2 text-right">{{ row.staffPresentToday }}</td>
                                    </tr>
                                }
                            </tbody>
                        </table>
                    </div>
                }

            } @else if (!loading()) {
                <div class="card p-6 text-center text-muted-color">
                    Unable to load dashboard summary.
                </div>
            }

        </div>
    `,
    styles: [`
        .card {
            background: var(--surface-card);
            border: 1px solid var(--surface-border);
            border-radius: var(--content-border-radius);
        }
    `]
})
export class DashboardComponent implements OnInit {
    private auth       = inject(AuthService);
    private dashSvc    = inject(DashboardService);
    private branchSvc  = inject(BranchService);
    private toast      = inject(ToastService);

    username = signal('');
    loading  = signal(false);
    summary  = signal<DashboardSummaryDto | null>(null);
    branchOptions = signal<BranchDto[]>([]);
    branchId: number | null = null;
    branchComparison = signal<BranchComparisonRowDto[]>([]);

    ngOnInit(): void {
        const user = this.auth.currentUser();
        this.username.set(user?.username ?? 'Admin');
        this.loadBranches();
        this.load();
        this.loadBranchComparison();
    }

    private loadBranches(): void {
        this.branchSvc.getAll().subscribe({ next: res => { if (res.success) this.branchOptions.set(res.data); } });
    }

    private loadBranchComparison(): void {
        this.dashSvc.getBranchComparison().subscribe({
            next: res => { if (res.success) this.branchComparison.set(res.data); }
        });
    }

    load(): void {
        this.loading.set(true);
        this.dashSvc.getSummary(this.branchId).subscribe({
            next: res => {
                if (res.success) this.summary.set(res.data);
                else this.toast.error(res.message || 'Failed to load dashboard summary.');
                this.loading.set(false);
            },
            error: () => {
                this.toast.error('Failed to load dashboard summary.');
                this.loading.set(false);
            }
        });
    }

    growthClass(growth: number | null): string {
        if (growth == null) return 'text-muted-color';
        return growth >= 0 ? 'text-primary' : 'text-red-500';
    }

    salesCards(s: DashboardSummaryDto): KpiCard[] {
        const g = s.sales.growthVsYesterdayPercent;
        return [
            {
                label: 'Today',
                value: s.sales.today.toLocaleString(undefined, { minimumFractionDigits: 2, maximumFractionDigits: 2 }),
                icon: 'pi pi-dollar',
                accentClass: g == null ? 'text-muted-color' : (g >= 0 ? 'text-primary' : 'text-red-500'),
                sub: g != null ? `${g >= 0 ? '+' : ''}${g.toFixed(1)}% vs yesterday` : undefined
            },
            {
                label: 'This Week',
                value: s.sales.thisWeek.toLocaleString(undefined, { minimumFractionDigits: 2, maximumFractionDigits: 2 }),
                icon: 'pi pi-calendar',
                accentClass: ''
            },
            {
                label: 'This Month',
                value: s.sales.thisMonth.toLocaleString(undefined, { minimumFractionDigits: 2, maximumFractionDigits: 2 }),
                icon: 'pi pi-calendar-plus',
                accentClass: ''
            },
            {
                label: 'This Year',
                value: s.sales.thisYear.toLocaleString(undefined, { minimumFractionDigits: 2, maximumFractionDigits: 2 }),
                icon: 'pi pi-chart-line',
                accentClass: ''
            }
        ];
    }
}
