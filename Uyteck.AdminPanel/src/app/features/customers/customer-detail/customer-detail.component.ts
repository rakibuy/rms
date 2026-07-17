// ============================================================
// customer-detail.component.ts – read-only order history + favorites
// ============================================================
import { Component, inject, input, OnInit, signal } from '@angular/core';
import { CommonModule, CurrencyPipe, DatePipe } from '@angular/common';
import { TagModule } from 'primeng/tag';
import { TableModule } from 'primeng/table';
import { CustomerService } from '../services/customer.service';
import { CustomerDto, CustomerOrderHistoryItemDto, CustomerFavoriteItemDto } from '../models/customer.models';

@Component({
    selector: 'app-customer-detail',
    standalone: true,
    imports: [CommonModule, CurrencyPipe, DatePipe, TagModule, TableModule],
    template: `
        <div class="flex flex-col gap-4 pt-2">

            <div class="grid grid-cols-3 gap-3 text-center">
                <div class="p-3 rounded-border bg-surface-50 dark:bg-surface-800">
                    <div class="text-xs text-muted-color">Loyalty Points</div>
                    <div class="text-xl font-semibold text-primary">{{ customer().loyaltyPoints }}</div>
                </div>
                <div class="p-3 rounded-border bg-surface-50 dark:bg-surface-800">
                    <div class="text-xs text-muted-color">Wallet Balance</div>
                    <div class="text-xl font-semibold text-primary">{{ customer().walletBalance | currency:'BDT' }}</div>
                </div>
                <div class="p-3 rounded-border bg-surface-50 dark:bg-surface-800">
                    <div class="text-xs text-muted-color">Membership</div>
                    <div class="text-xl font-semibold text-primary">{{ customer().membershipLevelName ?? '—' }}</div>
                </div>
            </div>

            <div>
                <h4 class="text-sm font-semibold mb-2 text-surface-900 dark:text-surface-0">Order History</h4>
                @if (loadingHistory()) {
                    <p class="text-sm text-muted-color">Loading...</p>
                } @else if (orderHistory().length === 0) {
                    <p class="text-sm text-muted-color">No orders yet.</p>
                } @else {
                    <p-table [value]="orderHistory()" [scrollable]="true" scrollHeight="220px" styleClass="p-datatable-sm">
                        <ng-template pTemplate="header">
                            <tr>
                                <th>Order #</th>
                                <th>Status</th>
                                <th>Payment</th>
                                <th class="text-right">Total</th>
                                <th>Date</th>
                            </tr>
                        </ng-template>
                        <ng-template pTemplate="body" let-o>
                            <tr>
                                <td>{{ o.orderNumber }}</td>
                                <td><p-tag [value]="o.status" severity="info" /></td>
                                <td><p-tag [value]="o.paymentStatus" [severity]="o.paymentStatus === 'PAID' ? 'success' : 'warn'" /></td>
                                <td class="text-right">{{ o.totalAmount | currency:'BDT' }}</td>
                                <td>{{ o.createdAt | date:'MMM d, y' }}</td>
                            </tr>
                        </ng-template>
                    </p-table>
                }
            </div>

            <div>
                <h4 class="text-sm font-semibold mb-2 text-surface-900 dark:text-surface-0">Favorite Items</h4>
                @if (loadingFavorites()) {
                    <p class="text-sm text-muted-color">Loading...</p>
                } @else if (favoriteItems().length === 0) {
                    <p class="text-sm text-muted-color">No order history to derive favorites from.</p>
                } @else {
                    <p-table [value]="favoriteItems()" styleClass="p-datatable-sm">
                        <ng-template pTemplate="header">
                            <tr>
                                <th>Item</th>
                                <th class="text-right">Times Ordered</th>
                                <th class="text-right">Total Qty</th>
                            </tr>
                        </ng-template>
                        <ng-template pTemplate="body" let-f>
                            <tr>
                                <td>{{ f.menuItemName }}</td>
                                <td class="text-right">{{ f.timesOrdered }}</td>
                                <td class="text-right">{{ f.totalQuantity }}</td>
                            </tr>
                        </ng-template>
                    </p-table>
                }
            </div>

        </div>
    `
})
export class CustomerDetailComponent implements OnInit {
    customer = input.required<CustomerDto>();

    private customerSvc = inject(CustomerService);

    orderHistory   = signal<CustomerOrderHistoryItemDto[]>([]);
    favoriteItems  = signal<CustomerFavoriteItemDto[]>([]);
    loadingHistory = signal(true);
    loadingFavorites = signal(true);

    ngOnInit(): void {
        const id = this.customer().id;

        this.customerSvc.getOrderHistory(id).subscribe({
            next: res => { if (res.success) this.orderHistory.set(res.data); this.loadingHistory.set(false); },
            error: () => this.loadingHistory.set(false)
        });

        this.customerSvc.getFavoriteItems(id).subscribe({
            next: res => { if (res.success) this.favoriteItems.set(res.data); this.loadingFavorites.set(false); },
            error: () => this.loadingFavorites.set(false)
        });
    }
}
