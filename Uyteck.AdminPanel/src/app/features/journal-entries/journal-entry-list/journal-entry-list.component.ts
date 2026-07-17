import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TableLazyLoadEvent } from 'primeng/table';
import { DialogModule } from 'primeng/dialog';
import { CardModule } from 'primeng/card';
import { TagModule } from 'primeng/tag';
import { UyteckTable } from '@/app/shared/components/uyteck-table/uyteck-table';
import { UyteckColumn, UyteckTableConfig } from '@/app/shared/models/table.models';
import { JournalEntryService } from '../services/journal-entry.service';
import { JournalEntryDto, JournalEntryFilterDto, TrialBalanceDto } from '../models/journal-entry.models';
import { ToastService } from '@/app/core/services/toast.service';
import { JournalEntryFormComponent } from '../journal-entry-form/journal-entry-form.component';

@Component({
    selector: 'app-journal-entry-list',
    standalone: true,
    imports: [CommonModule, UyteckTable, DialogModule, CardModule, TagModule, JournalEntryFormComponent],
    template: `
        <div class="flex flex-col gap-4">

            <div class="card p-4">
                <div class="flex items-center justify-between flex-wrap gap-2 mb-3">
                    <h3 class="text-base font-semibold m-0">Trial Balance</h3>
                    @if (trialBalance()) {
                        <p-tag [severity]="trialBalance()!.isBalanced ? 'success' : 'danger'"
                               [value]="trialBalance()!.isBalanced ? 'Balanced' : 'Out of Balance'" />
                    }
                </div>

                @if (trialBalance(); as tb) {
                    <div class="overflow-x-auto">
                        <table class="w-full text-sm">
                            <thead>
                                <tr class="border-b border-surface-200 dark:border-surface-700">
                                    <th class="text-left py-2 px-2 text-muted-color font-medium">Account</th>
                                    <th class="text-right py-2 px-2 text-muted-color font-medium">Total Debit</th>
                                    <th class="text-right py-2 px-2 text-muted-color font-medium">Total Credit</th>
                                </tr>
                            </thead>
                            <tbody>
                                @for (row of tb.rows; track row.accountName) {
                                    <tr class="border-b border-surface-100 dark:border-surface-800">
                                        <td class="py-2 px-2">{{ row.accountName }}</td>
                                        <td class="py-2 px-2 text-right">{{ row.totalDebit | number:'1.2-2' }}</td>
                                        <td class="py-2 px-2 text-right">{{ row.totalCredit | number:'1.2-2' }}</td>
                                    </tr>
                                }
                                @if (!tb.rows.length) {
                                    <tr><td colspan="3" class="py-4 text-center text-muted-color">No journal entries yet.</td></tr>
                                }
                            </tbody>
                            <tfoot>
                                <tr class="font-semibold border-t border-surface-200 dark:border-surface-700">
                                    <td class="py-2 px-2">Total</td>
                                    <td class="py-2 px-2 text-right">{{ tb.grandTotalDebit | number:'1.2-2' }}</td>
                                    <td class="py-2 px-2 text-right">{{ tb.grandTotalCredit | number:'1.2-2' }}</td>
                                </tr>
                            </tfoot>
                        </table>
                    </div>
                }
            </div>

            <div class="card p-4">
                <uyteck-table
                    [columns]="columns"
                    [data]="items()"
                    [config]="tableConfig()"
                    [loading]="loading()"
                    menuUrl="/journal-entries"
                    (onLazyLoad)="onLazyLoad($event)"
                    (onAddClick)="openForm()"
                />
            </div>

        </div>

        <p-dialog
            [(visible)]="showForm"
            header="New Journal Entry"
            [modal]="true"
            [style]="{width: '520px'}"
            [draggable]="false"
        >
            @if (showForm) {
                <app-journal-entry-form
                    (saved)="onSaved()"
                    (cancelled)="showForm = false"
                />
            }
        </p-dialog>
    `
})
export class JournalEntryListComponent implements OnInit {
    private journalSvc = inject(JournalEntryService);
    private toast      = inject(ToastService);

    items    = signal<JournalEntryDto[]>([]);
    loading  = signal(true);
    showForm = false;
    trialBalance = signal<TrialBalanceDto | null>(null);

    private currentFilter: JournalEntryFilterDto = {
        page: 1, pageSize: 10, sortField: 'entryDate', sortOrder: -1
    };

    readonly columns: UyteckColumn[] = [
        { field: 'entryDate',         header: 'Date',           type: 'date', sortable: true, minWidth: '110px' },
        { field: 'description',       header: 'Description',    minWidth: '200px' },
        { field: 'debitAccountName',  header: 'Debit Account',  minWidth: '160px' },
        { field: 'creditAccountName', header: 'Credit Account', minWidth: '160px' },
        { field: 'amount',            header: 'Amount', type: 'currency', currencyCode: 'BDT', align: 'right', minWidth: '120px' },
        { field: 'createdByName',     header: 'Created By', minWidth: '140px', hideOnMobile: true }
    ];

    tableConfig = signal<UyteckTableConfig>({
        title:              'Journal Entries',
        lazy:               true,
        totalRecords:       0,
        rows:               10,
        rowsPerPageOptions: [10, 25, 50],
        sortField:          'entryDate',
        sortOrder:          -1,
        globalFilter:       false,
        addButton:          true,
        addButtonLabel:     'Add Journal Entry',
        showEditAction:     false,
        showDeleteAction:   false,
        striped:            true
    });

    ngOnInit(): void {
        this.loadData();
        this.loadTrialBalance();
    }

    onLazyLoad(event: TableLazyLoadEvent): void {
        const page     = Math.floor((event.first ?? 0) / (event.rows ?? 10)) + 1;
        const pageSize = event.rows ?? 10;
        this.currentFilter = {
            ...this.currentFilter,
            page,
            pageSize,
            sortField: (event.sortField as string) ?? 'entryDate',
            sortOrder: event.sortOrder ?? -1
        };
        this.loadData();
    }

    private loadData(): void {
        this.loading.set(true);
        this.journalSvc.getPaged(this.currentFilter).subscribe({
            next: res => {
                if (res.success) {
                    this.items.set(res.data.items);
                    this.tableConfig.update(c => ({ ...c, totalRecords: res.data.totalCount }));
                }
                this.loading.set(false);
            },
            error: () => this.loading.set(false)
        });
    }

    private loadTrialBalance(): void {
        this.journalSvc.getTrialBalance().subscribe({
            next: res => { if (res.success) this.trialBalance.set(res.data); }
        });
    }

    openForm(): void {
        this.showForm = true;
    }

    onSaved(): void {
        this.showForm = false;
        this.toast.success('Journal entry created successfully.');
        this.loadData();
        this.loadTrialBalance();
    }
}
