// ============================================================
// accounting-reports.component.ts – Read-only accounting reports dashboard
// Date-range + branch filter at the top, tabs per report below.
// ============================================================
import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { SelectModule } from 'primeng/select';
import { DatePickerModule } from 'primeng/datepicker';
import { TabsModule } from 'primeng/tabs';
import { TagModule } from 'primeng/tag';
import { AccountingReportService } from './services/accounting-report.service';
import {
    IncomeSummaryDto, CashBookDto, BankBookDto, ProfitAndLossDto, BalanceSheetSnapshotDto
} from './models/accounting-report.models';
import { BranchService } from '@/app/features/branches/services/branch.service';
import { BranchDto } from '@/app/features/branches/models/branch.models';
import { ToastService } from '@/app/core/services/toast.service';

function toDateOnly(d: Date): string {
    const y = d.getFullYear();
    const m = String(d.getMonth() + 1).padStart(2, '0');
    const day = String(d.getDate()).padStart(2, '0');
    return `${y}-${m}-${day}`;
}

@Component({
    selector: 'app-accounting-reports',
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
                    <p-button label="Run Reports" icon="pi pi-refresh" [loading]="loading()" (onClick)="loadAll()" />
                </div>
            </div>

            <!-- Reports -->
            <div class="card p-4">
                <p-tabs value="income">
                    <p-tablist>
                        <p-tab value="income">Income Summary</p-tab>
                        <p-tab value="cash">Cash Book</p-tab>
                        <p-tab value="bank">Bank Book</p-tab>
                        <p-tab value="pnl">Profit &amp; Loss</p-tab>
                        <p-tab value="balance">Balance Sheet</p-tab>
                    </p-tablist>
                    <p-tabpanels>

                        <!-- Income Summary -->
                        <p-tabpanel value="income">
                            @if (incomeSummary(); as inc) {
                                <div class="flex flex-col gap-4 pt-3">
                                    <div class="text-lg font-semibold">
                                        Total Income: <span class="text-primary">{{ inc.totalIncome | number:'1.2-2' }}</span>
                                    </div>

                                    <div class="grid grid-cols-1 lg:grid-cols-2 gap-4">
                                        <div>
                                            <h4 class="text-sm font-semibold text-muted-color mb-2">By Day</h4>
                                            <table class="w-full text-sm">
                                                <thead>
                                                    <tr class="border-b border-surface-200 dark:border-surface-700">
                                                        <th class="text-left py-2 px-2 text-muted-color font-medium">Date</th>
                                                        <th class="text-right py-2 px-2 text-muted-color font-medium">Amount</th>
                                                    </tr>
                                                </thead>
                                                <tbody>
                                                    @for (row of inc.byDay; track row.date) {
                                                        <tr class="border-b border-surface-100 dark:border-surface-800">
                                                            <td class="py-2 px-2">{{ row.date | date:'yyyy-MM-dd' }}</td>
                                                            <td class="py-2 px-2 text-right">{{ row.amount | number:'1.2-2' }}</td>
                                                        </tr>
                                                    }
                                                    @if (!inc.byDay.length) {
                                                        <tr><td colspan="2" class="py-4 text-center text-muted-color">No data for this range.</td></tr>
                                                    }
                                                </tbody>
                                            </table>
                                        </div>

                                        <div>
                                            <h4 class="text-sm font-semibold text-muted-color mb-2">By Payment Method</h4>
                                            <table class="w-full text-sm">
                                                <thead>
                                                    <tr class="border-b border-surface-200 dark:border-surface-700">
                                                        <th class="text-left py-2 px-2 text-muted-color font-medium">Method</th>
                                                        <th class="text-right py-2 px-2 text-muted-color font-medium">Amount</th>
                                                    </tr>
                                                </thead>
                                                <tbody>
                                                    @for (row of inc.byPaymentMethod; track row.paymentMethod) {
                                                        <tr class="border-b border-surface-100 dark:border-surface-800">
                                                            <td class="py-2 px-2">{{ row.paymentMethod }}</td>
                                                            <td class="py-2 px-2 text-right">{{ row.amount | number:'1.2-2' }}</td>
                                                        </tr>
                                                    }
                                                    @if (!inc.byPaymentMethod.length) {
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

                        <!-- Cash Book -->
                        <p-tabpanel value="cash">
                            @if (cashBook(); as cb) {
                                <div class="flex flex-col gap-3 pt-3">
                                    <div class="flex flex-wrap gap-6 text-sm">
                                        <div>Total Inflow: <span class="font-semibold text-primary">{{ cb.totalInflow | number:'1.2-2' }}</span></div>
                                        <div>Total Outflow: <span class="font-semibold text-primary">{{ cb.totalOutflow | number:'1.2-2' }}</span></div>
                                        <div>Closing Balance: <span class="font-semibold text-primary">{{ cb.closingBalance | number:'1.2-2' }}</span></div>
                                    </div>
                                    <table class="w-full text-sm">
                                        <thead>
                                            <tr class="border-b border-surface-200 dark:border-surface-700">
                                                <th class="text-left py-2 px-2 text-muted-color font-medium">Date</th>
                                                <th class="text-left py-2 px-2 text-muted-color font-medium">Description</th>
                                                <th class="text-left py-2 px-2 text-muted-color font-medium">Source</th>
                                                <th class="text-right py-2 px-2 text-muted-color font-medium">Inflow</th>
                                                <th class="text-right py-2 px-2 text-muted-color font-medium">Outflow</th>
                                                <th class="text-right py-2 px-2 text-muted-color font-medium">Balance</th>
                                            </tr>
                                        </thead>
                                        <tbody>
                                            @for (row of cb.rows; track $index) {
                                                <tr class="border-b border-surface-100 dark:border-surface-800">
                                                    <td class="py-2 px-2">{{ row.date | date:'yyyy-MM-dd' }}</td>
                                                    <td class="py-2 px-2">{{ row.description }}</td>
                                                    <td class="py-2 px-2">{{ row.source }}</td>
                                                    <td class="py-2 px-2 text-right">{{ row.inflow ? (row.inflow | number:'1.2-2') : '-' }}</td>
                                                    <td class="py-2 px-2 text-right">{{ row.outflow ? (row.outflow | number:'1.2-2') : '-' }}</td>
                                                    <td class="py-2 px-2 text-right">{{ row.runningBalance | number:'1.2-2' }}</td>
                                                </tr>
                                            }
                                            @if (!cb.rows.length) {
                                                <tr><td colspan="6" class="py-4 text-center text-muted-color">No transactions for this range.</td></tr>
                                            }
                                        </tbody>
                                    </table>
                                    <p class="text-xs text-muted-color italic mt-2">{{ cb.notes }}</p>
                                </div>
                            } @else {
                                <p class="text-muted-color pt-3">Run the report to see results.</p>
                            }
                        </p-tabpanel>

                        <!-- Bank Book -->
                        <p-tabpanel value="bank">
                            @if (bankBook(); as bb) {
                                <div class="flex flex-col gap-3 pt-3">
                                    <div class="flex flex-wrap gap-6 text-sm">
                                        <div>Total Inflow: <span class="font-semibold text-primary">{{ bb.totalInflow | number:'1.2-2' }}</span></div>
                                        <div>Total Outflow: <span class="font-semibold text-primary">{{ bb.totalOutflow | number:'1.2-2' }}</span></div>
                                        <div>Closing Balance: <span class="font-semibold text-primary">{{ bb.closingBalance | number:'1.2-2' }}</span></div>
                                    </div>
                                    <table class="w-full text-sm">
                                        <thead>
                                            <tr class="border-b border-surface-200 dark:border-surface-700">
                                                <th class="text-left py-2 px-2 text-muted-color font-medium">Date</th>
                                                <th class="text-left py-2 px-2 text-muted-color font-medium">Description</th>
                                                <th class="text-left py-2 px-2 text-muted-color font-medium">Source</th>
                                                <th class="text-right py-2 px-2 text-muted-color font-medium">Inflow</th>
                                                <th class="text-right py-2 px-2 text-muted-color font-medium">Outflow</th>
                                                <th class="text-right py-2 px-2 text-muted-color font-medium">Balance</th>
                                            </tr>
                                        </thead>
                                        <tbody>
                                            @for (row of bb.rows; track $index) {
                                                <tr class="border-b border-surface-100 dark:border-surface-800">
                                                    <td class="py-2 px-2">{{ row.date | date:'yyyy-MM-dd' }}</td>
                                                    <td class="py-2 px-2">{{ row.description }}</td>
                                                    <td class="py-2 px-2">{{ row.source }}</td>
                                                    <td class="py-2 px-2 text-right">{{ row.inflow ? (row.inflow | number:'1.2-2') : '-' }}</td>
                                                    <td class="py-2 px-2 text-right">{{ row.outflow ? (row.outflow | number:'1.2-2') : '-' }}</td>
                                                    <td class="py-2 px-2 text-right">{{ row.runningBalance | number:'1.2-2' }}</td>
                                                </tr>
                                            }
                                            @if (!bb.rows.length) {
                                                <tr><td colspan="6" class="py-4 text-center text-muted-color">No transactions for this range.</td></tr>
                                            }
                                        </tbody>
                                    </table>
                                    <p class="text-xs text-muted-color italic mt-2">{{ bb.notes }}</p>
                                </div>
                            } @else {
                                <p class="text-muted-color pt-3">Run the report to see results.</p>
                            }
                        </p-tabpanel>

                        <!-- Profit & Loss -->
                        <p-tabpanel value="pnl">
                            @if (profitAndLoss(); as pl) {
                                <div class="flex flex-col gap-2 pt-3 max-w-md">
                                    <div class="flex justify-between py-2 border-b border-surface-100 dark:border-surface-800">
                                        <span>Revenue</span><span class="font-medium">{{ pl.revenue | number:'1.2-2' }}</span>
                                    </div>
                                    <div class="flex justify-between py-2 border-b border-surface-100 dark:border-surface-800">
                                        <span>Expenses</span><span class="font-medium">{{ pl.expenses | number:'1.2-2' }}</span>
                                    </div>
                                    @if (pl.cogsIncluded) {
                                        <div class="flex justify-between py-2 border-b border-surface-100 dark:border-surface-800">
                                            <span>COGS</span><span class="font-medium">{{ pl.cogs | number:'1.2-2' }}</span>
                                        </div>
                                    }
                                    <div class="flex justify-between py-2 text-lg font-semibold">
                                        <span>Net Profit</span>
                                        <span [class]="pl.netProfit >= 0 ? 'text-primary' : 'text-red-500'">{{ pl.netProfit | number:'1.2-2' }}</span>
                                    </div>
                                    <p class="text-xs text-muted-color italic mt-2">{{ pl.notes }}</p>
                                </div>
                            } @else {
                                <p class="text-muted-color pt-3">Run the report to see results.</p>
                            }
                        </p-tabpanel>

                        <!-- Balance Sheet Snapshot -->
                        <p-tabpanel value="balance">
                            @if (balanceSheet(); as bs) {
                                <div class="flex flex-col gap-2 pt-3 max-w-md">
                                    @if (bs.isApproximate) {
                                        <p-tag severity="warn" value="Approximate Snapshot" styleClass="mb-2 w-fit" />
                                    }
                                    <div class="font-semibold text-sm text-muted-color mt-1">Assets</div>
                                    <div class="flex justify-between py-2 border-b border-surface-100 dark:border-surface-800">
                                        <span>Cash on Hand (Estimate)</span><span class="font-medium">{{ bs.cashOnHandEstimate | number:'1.2-2' }}</span>
                                    </div>
                                    <div class="flex justify-between py-2 border-b border-surface-100 dark:border-surface-800">
                                        <span>Inventory Value</span><span class="font-medium">{{ bs.inventoryValue | number:'1.2-2' }}</span>
                                    </div>
                                    <div class="flex justify-between py-2 font-semibold">
                                        <span>Total Assets</span><span>{{ bs.totalAssets | number:'1.2-2' }}</span>
                                    </div>

                                    <div class="font-semibold text-sm text-muted-color mt-3">Liabilities</div>
                                    <div class="flex justify-between py-2 border-b border-surface-100 dark:border-surface-800">
                                        <span>Supplier Liabilities</span><span class="font-medium">{{ bs.supplierLiabilities | number:'1.2-2' }}</span>
                                    </div>
                                    <div class="flex justify-between py-2 font-semibold">
                                        <span>Total Liabilities</span><span>{{ bs.totalLiabilities | number:'1.2-2' }}</span>
                                    </div>
                                    <p class="text-xs text-muted-color italic mt-2">{{ bs.notes }}</p>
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
export class AccountingReportsComponent implements OnInit {
    private reportSvc = inject(AccountingReportService);
    private branchSvc = inject(BranchService);
    private toast     = inject(ToastService);

    loading = signal(false);
    branchOptions = signal<BranchDto[]>([]);

    dateFrom: Date = new Date(new Date().getFullYear(), new Date().getMonth(), 1);
    dateTo: Date   = new Date();
    branchId: number | null = null;

    incomeSummary = signal<IncomeSummaryDto | null>(null);
    cashBook      = signal<CashBookDto | null>(null);
    bankBook      = signal<BankBookDto | null>(null);
    profitAndLoss = signal<ProfitAndLossDto | null>(null);
    balanceSheet  = signal<BalanceSheetSnapshotDto | null>(null);

    ngOnInit(): void {
        this.loadBranches();
        this.loadAll();
    }

    private loadBranches(): void {
        this.branchSvc.getAll().subscribe({ next: res => { if (res.success) this.branchOptions.set(res.data); } });
    }

    loadAll(): void {
        const from = toDateOnly(this.dateFrom);
        const to   = toDateOnly(this.dateTo);
        this.loading.set(true);

        this.reportSvc.getIncomeSummary(this.branchId, from, to).subscribe({
            next: res => { if (res.success) this.incomeSummary.set(res.data); },
            error: () => this.toast.error('Failed to load income summary.')
        });
        this.reportSvc.getCashBook(this.branchId, from, to).subscribe({
            next: res => { if (res.success) this.cashBook.set(res.data); },
            error: () => this.toast.error('Failed to load cash book.')
        });
        this.reportSvc.getBankBook(this.branchId, from, to).subscribe({
            next: res => { if (res.success) this.bankBook.set(res.data); },
            error: () => this.toast.error('Failed to load bank book.')
        });
        this.reportSvc.getProfitAndLoss(this.branchId, from, to).subscribe({
            next: res => { if (res.success) this.profitAndLoss.set(res.data); },
            error: () => this.toast.error('Failed to load profit and loss.')
        });
        this.reportSvc.getBalanceSheetSnapshot(this.branchId).subscribe({
            next: res => { if (res.success) this.balanceSheet.set(res.data); },
            error: () => this.toast.error('Failed to load balance sheet snapshot.'),
            complete: () => this.loading.set(false)
        });
    }
}
