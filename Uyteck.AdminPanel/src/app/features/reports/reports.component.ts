// ============================================================
// reports.component.ts – Read-only reports dashboard (8 report types)
// Mirrors features/accounting-reports/accounting-reports.component.ts:
// date-range + branch filter at the top, tabs per report below.
// The active tab is driven by the route (each of the 8 menu items points
// at its own URL for permission gating), and switching tabs navigates.
// ============================================================
import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { SelectModule } from 'primeng/select';
import { DatePickerModule } from 'primeng/datepicker';
import { TabsModule } from 'primeng/tabs';
import { TagModule } from 'primeng/tag';
import { ReportService } from './services/report.service';
import {
    SalesReportDto, InventoryReportDto, CustomerReportDto, EmployeeReportDto,
    VatTaxReportDto, PurchaseReportDto, KitchenReportDto, DeliveryReportDto
} from './models/report.models';
import { BranchService } from '@/app/features/branches/services/branch.service';
import { BranchDto } from '@/app/features/branches/models/branch.models';
import { ToastService } from '@/app/core/services/toast.service';

function toDateOnly(d: Date): string {
    const y = d.getFullYear();
    const m = String(d.getMonth() + 1).padStart(2, '0');
    const day = String(d.getDate()).padStart(2, '0');
    return `${y}-${m}-${day}`;
}

type ReportTab = 'sales' | 'inventory' | 'customers' | 'employees' | 'tax' | 'purchases' | 'kitchen' | 'delivery';

const TAB_TO_URL: Record<ReportTab, string> = {
    sales: '/reports/sales',
    inventory: '/reports/inventory',
    customers: '/reports/customers',
    employees: '/reports/employees',
    tax: '/reports/tax',
    purchases: '/reports/purchases',
    kitchen: '/reports/kitchen',
    delivery: '/reports/delivery'
};

@Component({
    selector: 'app-reports',
    standalone: true,
    imports: [CommonModule, FormsModule, ButtonModule, SelectModule, DatePickerModule, TabsModule, TagModule],
    template: `
        <div class="flex flex-col gap-4">

            <!-- Filters -->
            <div class="card p-4">
                <div class="flex flex-wrap items-end gap-4">
                    <div>
                        <label class="block text-sm font-medium mb-1">From</label>
                        <p-datepicker [(ngModel)]="dateFrom" dateFormat="yy-mm-dd" styleClass="w-full" [showIcon]="true" />
                    </div>
                    <div>
                        <label class="block text-sm font-medium mb-1">To</label>
                        <p-datepicker [(ngModel)]="dateTo" dateFormat="yy-mm-dd" styleClass="w-full" [showIcon]="true" />
                    </div>
                    <div>
                        <label class="block text-sm font-medium mb-1">Branch</label>
                        <p-select
                            [(ngModel)]="branchId"
                            [options]="branchOptions()"
                            optionLabel="name"
                            optionValue="id"
                            placeholder="All Branches"
                            [showClear]="true"
                            [filter]="true"
                            filterBy="name"
                            styleClass="w-60"
                        />
                    </div>
                    <p-button label="Run Reports" icon="pi pi-refresh" [loading]="loading()" (onClick)="loadActiveTab()" />
                </div>
            </div>

            <!-- Reports -->
            <div class="card p-4">
                <p-tabs [value]="activeTab()" (valueChange)="onTabChange($event)">
                    <p-tablist>
                        <p-tab value="sales">Sales</p-tab>
                        <p-tab value="inventory">Inventory</p-tab>
                        <p-tab value="customers">Customers</p-tab>
                        <p-tab value="employees">Employees</p-tab>
                        <p-tab value="tax">VAT/Tax</p-tab>
                        <p-tab value="purchases">Purchases</p-tab>
                        <p-tab value="kitchen">Kitchen</p-tab>
                        <p-tab value="delivery">Delivery</p-tab>
                    </p-tablist>
                    <p-tabpanels>

                        <!-- Sales -->
                        <p-tabpanel value="sales">
                            @if (sales(); as s) {
                                <div class="flex flex-col gap-4 pt-3">
                                    <div class="flex flex-wrap gap-6 text-sm">
                                        <div>Total Sales: <span class="font-semibold text-primary">{{ s.totalSales | number:'1.2-2' }}</span></div>
                                        <div>Total Orders: <span class="font-semibold text-primary">{{ s.totalOrders }}</span></div>
                                    </div>

                                    <div class="grid grid-cols-1 lg:grid-cols-2 gap-4">
                                        <div>
                                            <h4 class="text-sm font-semibold text-muted-color mb-2">Sales Trend ({{ s.groupBy }})</h4>
                                            <table class="w-full text-sm">
                                                <thead>
                                                    <tr class="border-b border-surface-200 dark:border-surface-700">
                                                        <th class="text-left py-2 px-2 text-muted-color font-medium">Period</th>
                                                        <th class="text-right py-2 px-2 text-muted-color font-medium">Sales</th>
                                                        <th class="text-right py-2 px-2 text-muted-color font-medium">Orders</th>
                                                    </tr>
                                                </thead>
                                                <tbody>
                                                    @for (row of s.buckets; track row.period) {
                                                        <tr class="border-b border-surface-100 dark:border-surface-800">
                                                            <td class="py-2 px-2">{{ row.period }}</td>
                                                            <td class="py-2 px-2 text-right">{{ row.value | number:'1.2-2' }}</td>
                                                            <td class="py-2 px-2 text-right">{{ row.orderCount }}</td>
                                                        </tr>
                                                    }
                                                    @if (!s.buckets.length) {
                                                        <tr><td colspan="3" class="py-4 text-center text-muted-color">No data for this range.</td></tr>
                                                    }
                                                </tbody>
                                            </table>
                                        </div>

                                        <div>
                                            <h4 class="text-sm font-semibold text-muted-color mb-2">Top Selling Items</h4>
                                            <table class="w-full text-sm">
                                                <thead>
                                                    <tr class="border-b border-surface-200 dark:border-surface-700">
                                                        <th class="text-left py-2 px-2 text-muted-color font-medium">Item</th>
                                                        <th class="text-right py-2 px-2 text-muted-color font-medium">Qty</th>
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
                                                        <tr><td colspan="3" class="py-4 text-center text-muted-color">No data for this range.</td></tr>
                                                    }
                                                </tbody>
                                            </table>
                                        </div>
                                    </div>

                                    <div>
                                        <h4 class="text-sm font-semibold text-muted-color mb-2">Peak Hours</h4>
                                        <table class="w-full text-sm max-w-md">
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
                                                    <tr><td colspan="2" class="py-4 text-center text-muted-color">No data for this range.</td></tr>
                                                }
                                            </tbody>
                                        </table>
                                    </div>
                                </div>
                            } @else {
                                <p class="text-muted-color pt-3">Run the report to see results.</p>
                            }
                        </p-tabpanel>

                        <!-- Inventory -->
                        <p-tabpanel value="inventory">
                            @if (inventory(); as inv) {
                                <div class="flex flex-col gap-4 pt-3">
                                    <div class="flex flex-wrap gap-6 text-sm">
                                        <div>Total Inventory Value: <span class="font-semibold text-primary">{{ inv.totalInventoryValue | number:'1.2-2' }}</span></div>
                                        <div>Low Stock: <span class="font-semibold text-primary">{{ inv.lowStockCount }}</span></div>
                                        <div>Out of Stock: <span class="font-semibold text-primary">{{ inv.outOfStockCount }}</span></div>
                                        <div>Expiring Soon: <span class="font-semibold text-primary">{{ inv.expiringSoonCount }}</span></div>
                                    </div>

                                    <div>
                                        <h4 class="text-sm font-semibold text-muted-color mb-2">Low Stock Items</h4>
                                        <table class="w-full text-sm">
                                            <thead>
                                                <tr class="border-b border-surface-200 dark:border-surface-700">
                                                    <th class="text-left py-2 px-2 text-muted-color font-medium">Name</th>
                                                    <th class="text-right py-2 px-2 text-muted-color font-medium">Current Stock</th>
                                                    <th class="text-right py-2 px-2 text-muted-color font-medium">Reorder Level</th>
                                                </tr>
                                            </thead>
                                            <tbody>
                                                @for (row of inv.lowStockItems; track row['id']) {
                                                    <tr class="border-b border-surface-100 dark:border-surface-800">
                                                        <td class="py-2 px-2">{{ row['name'] }}</td>
                                                        <td class="py-2 px-2 text-right">{{ row['currentStock'] }}</td>
                                                        <td class="py-2 px-2 text-right">{{ row['reorderLevel'] }}</td>
                                                    </tr>
                                                }
                                                @if (!inv.lowStockItems.length) {
                                                    <tr><td colspan="3" class="py-4 text-center text-muted-color">No low stock items.</td></tr>
                                                }
                                            </tbody>
                                        </table>
                                    </div>

                                    <div>
                                        <h4 class="text-sm font-semibold text-muted-color mb-2">Expiring Soon</h4>
                                        <table class="w-full text-sm">
                                            <thead>
                                                <tr class="border-b border-surface-200 dark:border-surface-700">
                                                    <th class="text-left py-2 px-2 text-muted-color font-medium">Raw Material</th>
                                                    <th class="text-left py-2 px-2 text-muted-color font-medium">Expiry Date</th>
                                                    <th class="text-right py-2 px-2 text-muted-color font-medium">Quantity</th>
                                                </tr>
                                            </thead>
                                            <tbody>
                                                @for (row of inv.expiringItems; track $index) {
                                                    <tr class="border-b border-surface-100 dark:border-surface-800">
                                                        <td class="py-2 px-2">{{ row['rawMaterialName'] }}</td>
                                                        <td class="py-2 px-2">{{ row['expiryDate'] | date:'yyyy-MM-dd' }}</td>
                                                        <td class="py-2 px-2 text-right">{{ row['quantity'] }}</td>
                                                    </tr>
                                                }
                                                @if (!inv.expiringItems.length) {
                                                    <tr><td colspan="3" class="py-4 text-center text-muted-color">No items expiring soon.</td></tr>
                                                }
                                            </tbody>
                                        </table>
                                    </div>
                                </div>
                            } @else {
                                <p class="text-muted-color pt-3">Run the report to see results.</p>
                            }
                        </p-tabpanel>

                        <!-- Customers -->
                        <p-tabpanel value="customers">
                            @if (customers(); as c) {
                                <div class="flex flex-col gap-4 pt-3">
                                    <div class="flex flex-wrap gap-6 text-sm">
                                        <div>New Customers: <span class="font-semibold text-primary">{{ c.newCustomers }}</span></div>
                                        <div>Returning Customers: <span class="font-semibold text-primary">{{ c.returningCustomers }}</span></div>
                                        <div>Total in Period: <span class="font-semibold text-primary">{{ c.totalCustomersInPeriod }}</span></div>
                                    </div>
                                    <div>
                                        <h4 class="text-sm font-semibold text-muted-color mb-2">Top Customers</h4>
                                        <table class="w-full text-sm">
                                            <thead>
                                                <tr class="border-b border-surface-200 dark:border-surface-700">
                                                    <th class="text-left py-2 px-2 text-muted-color font-medium">Name</th>
                                                    <th class="text-left py-2 px-2 text-muted-color font-medium">Phone</th>
                                                    <th class="text-right py-2 px-2 text-muted-color font-medium">Orders</th>
                                                    <th class="text-right py-2 px-2 text-muted-color font-medium">Total Spend</th>
                                                </tr>
                                            </thead>
                                            <tbody>
                                                @for (row of c.topCustomers; track row.customerId) {
                                                    <tr class="border-b border-surface-100 dark:border-surface-800">
                                                        <td class="py-2 px-2">{{ row.name }}</td>
                                                        <td class="py-2 px-2">{{ row.phone }}</td>
                                                        <td class="py-2 px-2 text-right">{{ row.orderCount }}</td>
                                                        <td class="py-2 px-2 text-right">{{ row.totalSpend | number:'1.2-2' }}</td>
                                                    </tr>
                                                }
                                                @if (!c.topCustomers.length) {
                                                    <tr><td colspan="4" class="py-4 text-center text-muted-color">No data for this range.</td></tr>
                                                }
                                            </tbody>
                                        </table>
                                    </div>
                                </div>
                            } @else {
                                <p class="text-muted-color pt-3">Run the report to see results.</p>
                            }
                        </p-tabpanel>

                        <!-- Employees -->
                        <p-tabpanel value="employees">
                            @if (employees(); as e) {
                                <div class="pt-3">
                                    <table class="w-full text-sm">
                                        <thead>
                                            <tr class="border-b border-surface-200 dark:border-surface-700">
                                                <th class="text-left py-2 px-2 text-muted-color font-medium">Code</th>
                                                <th class="text-left py-2 px-2 text-muted-color font-medium">Name</th>
                                                <th class="text-right py-2 px-2 text-muted-color font-medium">Present</th>
                                                <th class="text-right py-2 px-2 text-muted-color font-medium">Absent</th>
                                                <th class="text-right py-2 px-2 text-muted-color font-medium">Late</th>
                                                <th class="text-right py-2 px-2 text-muted-color font-medium">Half Day</th>
                                                <th class="text-right py-2 px-2 text-muted-color font-medium">On Leave</th>
                                                <th class="text-right py-2 px-2 text-muted-color font-medium">Worked Hrs</th>
                                                <th class="text-right py-2 px-2 text-muted-color font-medium">Overtime Hrs</th>
                                            </tr>
                                        </thead>
                                        <tbody>
                                            @for (row of e.employees; track row.employeeProfileId) {
                                                <tr class="border-b border-surface-100 dark:border-surface-800">
                                                    <td class="py-2 px-2">{{ row.employeeCode }}</td>
                                                    <td class="py-2 px-2">{{ row.employeeName }}</td>
                                                    <td class="py-2 px-2 text-right">{{ row.presentDays }}</td>
                                                    <td class="py-2 px-2 text-right">{{ row.absentDays }}</td>
                                                    <td class="py-2 px-2 text-right">{{ row.lateDays }}</td>
                                                    <td class="py-2 px-2 text-right">{{ row.halfDays }}</td>
                                                    <td class="py-2 px-2 text-right">{{ row.onLeaveDays }}</td>
                                                    <td class="py-2 px-2 text-right">{{ row.totalWorkedHours | number:'1.1-1' }}</td>
                                                    <td class="py-2 px-2 text-right">{{ row.totalOvertimeHours | number:'1.1-1' }}</td>
                                                </tr>
                                            }
                                            @if (!e.employees.length) {
                                                <tr><td colspan="9" class="py-4 text-center text-muted-color">No data for this range.</td></tr>
                                            }
                                        </tbody>
                                    </table>
                                </div>
                            } @else {
                                <p class="text-muted-color pt-3">Run the report to see results.</p>
                            }
                        </p-tabpanel>

                        <!-- VAT/Tax -->
                        <p-tabpanel value="tax">
                            @if (vatTax(); as v) {
                                <div class="flex flex-col gap-4 pt-3">
                                    <div class="flex flex-wrap gap-6 text-sm">
                                        <div>Total VAT: <span class="font-semibold text-primary">{{ v.totalVat | number:'1.2-2' }}</span></div>
                                        <div>Total Tax: <span class="font-semibold text-primary">{{ v.totalTax | number:'1.2-2' }}</span></div>
                                        <div>Total Service Charge: <span class="font-semibold text-primary">{{ v.totalServiceCharge | number:'1.2-2' }}</span></div>
                                        <div>Grand Total: <span class="font-semibold text-primary">{{ v.grandTotal | number:'1.2-2' }}</span></div>
                                    </div>
                                    <table class="w-full text-sm">
                                        <thead>
                                            <tr class="border-b border-surface-200 dark:border-surface-700">
                                                <th class="text-left py-2 px-2 text-muted-color font-medium">Date</th>
                                                <th class="text-right py-2 px-2 text-muted-color font-medium">VAT</th>
                                                <th class="text-right py-2 px-2 text-muted-color font-medium">Tax</th>
                                                <th class="text-right py-2 px-2 text-muted-color font-medium">Service Charge</th>
                                            </tr>
                                        </thead>
                                        <tbody>
                                            @for (row of v.byDay; track row.date) {
                                                <tr class="border-b border-surface-100 dark:border-surface-800">
                                                    <td class="py-2 px-2">{{ row.date | date:'yyyy-MM-dd' }}</td>
                                                    <td class="py-2 px-2 text-right">{{ row.vatAmount | number:'1.2-2' }}</td>
                                                    <td class="py-2 px-2 text-right">{{ row.taxAmount | number:'1.2-2' }}</td>
                                                    <td class="py-2 px-2 text-right">{{ row.serviceChargeAmount | number:'1.2-2' }}</td>
                                                </tr>
                                            }
                                            @if (!v.byDay.length) {
                                                <tr><td colspan="4" class="py-4 text-center text-muted-color">No data for this range.</td></tr>
                                            }
                                        </tbody>
                                    </table>
                                </div>
                            } @else {
                                <p class="text-muted-color pt-3">Run the report to see results.</p>
                            }
                        </p-tabpanel>

                        <!-- Purchases -->
                        <p-tabpanel value="purchases">
                            @if (purchases(); as p) {
                                <div class="flex flex-col gap-4 pt-3">
                                    <div class="flex flex-wrap gap-6 text-sm">
                                        <div>Total Purchases: <span class="font-semibold text-primary">{{ p.totalPurchaseAmount | number:'1.2-2' }}</span></div>
                                        <div>Total Paid: <span class="font-semibold text-primary">{{ p.totalPaidAmount | number:'1.2-2' }}</span></div>
                                        <div>Total Due: <span class="font-semibold text-primary">{{ p.totalDueAmount | number:'1.2-2' }}</span></div>
                                    </div>

                                    <div class="grid grid-cols-1 lg:grid-cols-2 gap-4">
                                        <div>
                                            <h4 class="text-sm font-semibold text-muted-color mb-2">By Supplier</h4>
                                            <table class="w-full text-sm">
                                                <thead>
                                                    <tr class="border-b border-surface-200 dark:border-surface-700">
                                                        <th class="text-left py-2 px-2 text-muted-color font-medium">Supplier</th>
                                                        <th class="text-right py-2 px-2 text-muted-color font-medium">Orders</th>
                                                        <th class="text-right py-2 px-2 text-muted-color font-medium">Total</th>
                                                        <th class="text-right py-2 px-2 text-muted-color font-medium">Paid</th>
                                                    </tr>
                                                </thead>
                                                <tbody>
                                                    @for (row of p.bySupplier; track row.supplierId) {
                                                        <tr class="border-b border-surface-100 dark:border-surface-800">
                                                            <td class="py-2 px-2">{{ row.supplierName }}</td>
                                                            <td class="py-2 px-2 text-right">{{ row.orderCount }}</td>
                                                            <td class="py-2 px-2 text-right">{{ row.totalAmount | number:'1.2-2' }}</td>
                                                            <td class="py-2 px-2 text-right">{{ row.paidAmount | number:'1.2-2' }}</td>
                                                        </tr>
                                                    }
                                                    @if (!p.bySupplier.length) {
                                                        <tr><td colspan="4" class="py-4 text-center text-muted-color">No data for this range.</td></tr>
                                                    }
                                                </tbody>
                                            </table>
                                        </div>

                                        <div>
                                            <h4 class="text-sm font-semibold text-muted-color mb-2">By Period</h4>
                                            <table class="w-full text-sm">
                                                <thead>
                                                    <tr class="border-b border-surface-200 dark:border-surface-700">
                                                        <th class="text-left py-2 px-2 text-muted-color font-medium">Period</th>
                                                        <th class="text-right py-2 px-2 text-muted-color font-medium">Amount</th>
                                                    </tr>
                                                </thead>
                                                <tbody>
                                                    @for (row of p.byPeriod; track row.period) {
                                                        <tr class="border-b border-surface-100 dark:border-surface-800">
                                                            <td class="py-2 px-2">{{ row.period }}</td>
                                                            <td class="py-2 px-2 text-right">{{ row.amount | number:'1.2-2' }}</td>
                                                        </tr>
                                                    }
                                                    @if (!p.byPeriod.length) {
                                                        <tr><td colspan="2" class="py-4 text-center text-muted-color">No data for this range.</td></tr>
                                                    }
                                                </tbody>
                                            </table>
                                        </div>
                                    </div>
                                </div>
                            } @else {
                                <p class="text-muted-color pt-3">Run the report to see results.</p>
                            }
                        </p-tabpanel>

                        <!-- Kitchen -->
                        <p-tabpanel value="kitchen">
                            @if (kitchen(); as k) {
                                <div class="flex flex-col gap-4 pt-3">
                                    <div class="flex flex-wrap gap-6 text-sm">
                                        <div>Total Items: <span class="font-semibold text-primary">{{ k.totalItems }}</span></div>
                                        <div>Avg Prep Time (min): <span class="font-semibold text-primary">{{ k.averagePreparationTimeMinutes != null ? (k.averagePreparationTimeMinutes | number:'1.1-1') : 'N/A' }}</span></div>
                                        <div>Items w/ Recorded Prep Time: <span class="font-semibold text-primary">{{ k.itemsWithPreparationTimeRecorded }}</span></div>
                                    </div>

                                    <div class="grid grid-cols-1 lg:grid-cols-2 gap-4">
                                        <div>
                                            <h4 class="text-sm font-semibold text-muted-color mb-2">By Status</h4>
                                            <table class="w-full text-sm">
                                                <thead>
                                                    <tr class="border-b border-surface-200 dark:border-surface-700">
                                                        <th class="text-left py-2 px-2 text-muted-color font-medium">Status</th>
                                                        <th class="text-right py-2 px-2 text-muted-color font-medium">Count</th>
                                                    </tr>
                                                </thead>
                                                <tbody>
                                                    @for (row of k.byStatus; track row.status) {
                                                        <tr class="border-b border-surface-100 dark:border-surface-800">
                                                            <td class="py-2 px-2">{{ row.status }}</td>
                                                            <td class="py-2 px-2 text-right">{{ row.count }}</td>
                                                        </tr>
                                                    }
                                                    @if (!k.byStatus.length) {
                                                        <tr><td colspan="2" class="py-4 text-center text-muted-color">No data for this range.</td></tr>
                                                    }
                                                </tbody>
                                            </table>
                                        </div>

                                        <div>
                                            <h4 class="text-sm font-semibold text-muted-color mb-2">By Priority</h4>
                                            <table class="w-full text-sm">
                                                <thead>
                                                    <tr class="border-b border-surface-200 dark:border-surface-700">
                                                        <th class="text-left py-2 px-2 text-muted-color font-medium">Priority</th>
                                                        <th class="text-right py-2 px-2 text-muted-color font-medium">Count</th>
                                                    </tr>
                                                </thead>
                                                <tbody>
                                                    @for (row of k.byPriority; track row.priority) {
                                                        <tr class="border-b border-surface-100 dark:border-surface-800">
                                                            <td class="py-2 px-2">{{ row.priority }}</td>
                                                            <td class="py-2 px-2 text-right">{{ row.count }}</td>
                                                        </tr>
                                                    }
                                                    @if (!k.byPriority.length) {
                                                        <tr><td colspan="2" class="py-4 text-center text-muted-color">No data for this range.</td></tr>
                                                    }
                                                </tbody>
                                            </table>
                                        </div>
                                    </div>
                                    <p class="text-xs text-muted-color italic mt-2">{{ k.notes }}</p>
                                </div>
                            } @else {
                                <p class="text-muted-color pt-3">Run the report to see results.</p>
                            }
                        </p-tabpanel>

                        <!-- Delivery -->
                        <p-tabpanel value="delivery">
                            @if (delivery(); as d) {
                                <div class="flex flex-col gap-4 pt-3">
                                    <div class="flex flex-wrap gap-6 text-sm">
                                        <div>Total Deliveries: <span class="font-semibold text-primary">{{ d.totalDeliveries }}</span></div>
                                        <div>Avg Duration (min): <span class="font-semibold text-primary">{{ d.averageDeliveryDurationMinutes != null ? (d.averageDeliveryDurationMinutes | number:'1.1-1') : 'N/A' }}</span></div>
                                        <div>Total Delivery Charges: <span class="font-semibold text-primary">{{ d.totalDeliveryCharges | number:'1.2-2' }}</span></div>
                                    </div>
                                    <table class="w-full text-sm max-w-md">
                                        <thead>
                                            <tr class="border-b border-surface-200 dark:border-surface-700">
                                                <th class="text-left py-2 px-2 text-muted-color font-medium">Status</th>
                                                <th class="text-right py-2 px-2 text-muted-color font-medium">Count</th>
                                            </tr>
                                        </thead>
                                        <tbody>
                                            @for (row of d.byStatus; track row.status) {
                                                <tr class="border-b border-surface-100 dark:border-surface-800">
                                                    <td class="py-2 px-2">{{ row.status }}</td>
                                                    <td class="py-2 px-2 text-right">{{ row.count }}</td>
                                                </tr>
                                            }
                                            @if (!d.byStatus.length) {
                                                <tr><td colspan="2" class="py-4 text-center text-muted-color">No data for this range.</td></tr>
                                            }
                                        </tbody>
                                    </table>
                                </div>
                            } @else {
                                <p class="text-muted-color pt-3">Run the report to see results.</p>
                            }
                        </p-tabpanel>

                    </p-tabpanels>
                </p-tabs>
            </div>

        </div>
    `
})
export class ReportsComponent implements OnInit {
    private reportSvc = inject(ReportService);
    private branchSvc = inject(BranchService);
    private toast     = inject(ToastService);
    private route     = inject(ActivatedRoute);
    private router    = inject(Router);

    loading = signal(false);
    branchOptions = signal<BranchDto[]>([]);
    activeTab = signal<ReportTab>('sales');

    dateFrom: Date = new Date(new Date().getFullYear(), new Date().getMonth(), 1);
    dateTo: Date   = new Date();
    branchId: number | null = null;

    sales     = signal<SalesReportDto | null>(null);
    inventory = signal<InventoryReportDto | null>(null);
    customers = signal<CustomerReportDto | null>(null);
    employees = signal<EmployeeReportDto | null>(null);
    vatTax    = signal<VatTaxReportDto | null>(null);
    purchases = signal<PurchaseReportDto | null>(null);
    kitchen   = signal<KitchenReportDto | null>(null);
    delivery  = signal<DeliveryReportDto | null>(null);

    ngOnInit(): void {
        const tab = (this.route.snapshot.data['tab'] as ReportTab) ?? 'sales';
        this.activeTab.set(tab);
        this.loadBranches();
        this.loadActiveTab();
    }

    private loadBranches(): void {
        this.branchSvc.getAll().subscribe({ next: res => { if (res.success) this.branchOptions.set(res.data); } });
    }

    onTabChange(value: string | number | undefined): void {
        if (value == null) return;
        const tab = value as ReportTab;
        this.activeTab.set(tab);
        this.router.navigateByUrl(TAB_TO_URL[tab]);
        this.loadActiveTab();
    }

    loadActiveTab(): void {
        const from = toDateOnly(this.dateFrom);
        const to   = toDateOnly(this.dateTo);
        this.loading.set(true);

        const done = () => this.loading.set(false);

        switch (this.activeTab()) {
            case 'sales':
                this.reportSvc.getSalesReport(this.branchId, from, to, 'DAILY').subscribe({
                    next: res => { if (res.success) this.sales.set(res.data); done(); },
                    error: () => { this.toast.error('Failed to load sales report.'); done(); }
                });
                break;
            case 'inventory':
                this.reportSvc.getInventoryReport(this.branchId).subscribe({
                    next: res => { if (res.success) this.inventory.set(res.data); done(); },
                    error: () => { this.toast.error('Failed to load inventory report.'); done(); }
                });
                break;
            case 'customers':
                this.reportSvc.getCustomerReport(this.branchId, from, to).subscribe({
                    next: res => { if (res.success) this.customers.set(res.data); done(); },
                    error: () => { this.toast.error('Failed to load customer report.'); done(); }
                });
                break;
            case 'employees':
                this.reportSvc.getEmployeeReport(this.branchId, from, to).subscribe({
                    next: res => { if (res.success) this.employees.set(res.data); done(); },
                    error: () => { this.toast.error('Failed to load employee report.'); done(); }
                });
                break;
            case 'tax':
                this.reportSvc.getVatTaxReport(this.branchId, from, to).subscribe({
                    next: res => { if (res.success) this.vatTax.set(res.data); done(); },
                    error: () => { this.toast.error('Failed to load VAT/Tax report.'); done(); }
                });
                break;
            case 'purchases':
                this.reportSvc.getPurchaseReport(this.branchId, from, to).subscribe({
                    next: res => { if (res.success) this.purchases.set(res.data); done(); },
                    error: () => { this.toast.error('Failed to load purchase report.'); done(); }
                });
                break;
            case 'kitchen':
                this.reportSvc.getKitchenReport(this.branchId, from, to).subscribe({
                    next: res => { if (res.success) this.kitchen.set(res.data); done(); },
                    error: () => { this.toast.error('Failed to load kitchen report.'); done(); }
                });
                break;
            case 'delivery':
                this.reportSvc.getDeliveryReport(this.branchId, from, to).subscribe({
                    next: res => { if (res.success) this.delivery.set(res.data); done(); },
                    error: () => { this.toast.error('Failed to load delivery report.'); done(); }
                });
                break;
        }
    }
}
