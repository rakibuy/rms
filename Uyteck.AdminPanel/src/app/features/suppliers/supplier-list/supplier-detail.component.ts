// ============================================================
// supplier-detail.component.ts – due amount + purchase history (read-only)
// ============================================================
import { Component, inject, input, OnInit, signal } from '@angular/core';
import { CommonModule, CurrencyPipe, DatePipe } from '@angular/common';
import { TagModule } from 'primeng/tag';
import { SupplierService } from '../services/supplier.service';
import { SupplierDto, SupplierDueDto, SupplierPurchaseHistoryItemDto } from '../models/supplier.models';

@Component({
    selector: 'app-supplier-detail',
    standalone: true,
    imports: [CommonModule, CurrencyPipe, DatePipe, TagModule],
    template: `
        <div class="flex flex-col gap-4">
            <div class="flex items-center justify-between p-3 rounded-md bg-surface-50 dark:bg-surface-800">
                <span class="text-sm text-surface-600 dark:text-surface-300">Total Due</span>
                <span class="text-lg font-semibold text-primary">
                    {{ (due()?.totalDue ?? 0) | currency:'BDT ':'symbol':'1.2-2' }}
                </span>
            </div>

            <div>
                <div class="text-sm font-medium mb-2">Purchase History</div>
                @if (history().length === 0) {
                    <div class="text-xs text-muted-color italic">No purchase orders yet.</div>
                } @else {
                    <div class="flex flex-col gap-2 max-h-80 overflow-y-auto">
                        @for (po of history(); track po.purchaseOrderId) {
                            <div class="flex items-center justify-between text-sm border-b border-surface-200 dark:border-surface-700 pb-2">
                                <div class="flex flex-col">
                                    <span class="font-medium">{{ po.purchaseOrderNumber }}</span>
                                    <span class="text-xs text-muted-color">{{ po.orderDate | date:'medium' }}</span>
                                </div>
                                <div class="flex flex-col items-end gap-1">
                                    <p-tag [value]="po.status" [severity]="statusSeverity(po.status)" />
                                    <span class="text-xs text-muted-color">
                                        {{ po.paidAmount | currency:'BDT ':'symbol':'1.2-2' }} / {{ po.totalAmount | currency:'BDT ':'symbol':'1.2-2' }}
                                    </span>
                                </div>
                            </div>
                        }
                    </div>
                }
            </div>
        </div>
    `
})
export class SupplierDetailComponent implements OnInit {
    supplier = input.required<SupplierDto>();

    private supplierSvc = inject(SupplierService);

    due     = signal<SupplierDueDto | null>(null);
    history = signal<SupplierPurchaseHistoryItemDto[]>([]);

    ngOnInit(): void {
        const id = this.supplier().id;
        this.supplierSvc.getDue(id).subscribe({ next: res => { if (res.success) this.due.set(res.data); } });
        this.supplierSvc.getPurchaseHistory(id).subscribe({ next: res => { if (res.success) this.history.set(res.data); } });
    }

    statusSeverity(status: string): 'success' | 'info' | 'warn' | 'danger' | 'secondary' {
        switch (status) {
            case 'RECEIVED': return 'success';
            case 'PARTIALLY_RECEIVED': return 'info';
            case 'ORDERED': return 'warn';
            case 'CANCELLED': return 'danger';
            default: return 'secondary';
        }
    }
}
