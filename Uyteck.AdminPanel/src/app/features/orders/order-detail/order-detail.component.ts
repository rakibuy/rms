// ============================================================
// order-detail.component.ts – read-only order detail view
// Items, addons, totals, receipt download/send.
// ============================================================
import { Component, input, output, inject, signal, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { TagModule } from 'primeng/tag';
import { SelectModule } from 'primeng/select';
import { InputTextModule } from 'primeng/inputtext';
import { ToastService } from '@/app/core/services/toast.service';
import { OrderService } from '../services/order.service';
import { OrderDto } from '../models/order.models';

@Component({
    selector: 'app-order-detail',
    standalone: true,
    imports: [CommonModule, FormsModule, ButtonModule, TagModule, SelectModule, InputTextModule],
    template: `
        @if (order(); as o) {
            <div class="flex flex-col gap-3">
                <div class="flex items-center justify-between">
                    <div>
                        <div class="text-lg font-semibold text-surface-900 dark:text-surface-0">{{ o.orderNumber }}</div>
                        <div class="text-xs text-muted-color">{{ o.createdAt | date:'dd MMM yyyy, hh:mm a' }}</div>
                    </div>
                    <div class="flex gap-2">
                        <p-tag [value]="o.status" severity="info" />
                        <p-tag [value]="o.paymentStatus" [severity]="o.paymentStatus === 'PAID' ? 'success' : 'warn'" />
                    </div>
                </div>

                <div class="grid grid-cols-2 gap-2 text-sm">
                    <div><span class="text-muted-color">Type:</span> {{ o.orderType }}</div>
                    <div><span class="text-muted-color">Branch:</span> {{ o.branchName }}</div>
                    @if (o.tableNumber) { <div><span class="text-muted-color">Table:</span> {{ o.tableNumber }}</div> }
                    @if (o.customerName) { <div><span class="text-muted-color">Customer:</span> {{ o.customerName }}</div> }
                    @if (o.customerPhone) { <div><span class="text-muted-color">Phone:</span> {{ o.customerPhone }}</div> }
                    @if (o.deliveryAddress) { <div class="col-span-2"><span class="text-muted-color">Address:</span> {{ o.deliveryAddress }}</div> }
                </div>

                <div class="border-t border-surface-200 dark:border-surface-700 pt-2 flex flex-col gap-2 max-h-64 overflow-y-auto">
                    @for (item of o.items; track item.id) {
                        <div class="flex items-start justify-between text-sm">
                            <div>
                                <div class="font-medium text-surface-900 dark:text-surface-0">
                                    {{ item.quantity }} x {{ item.menuItemNameSnapshot }}
                                    @if (item.menuItemVariantName) {<span class="text-muted-color"> ({{ item.menuItemVariantName }})</span>}
                                </div>
                                @if (item.addons.length) {
                                    <div class="text-xs text-muted-color">+ {{ addonNames(item) }}</div>
                                }
                                @if (item.notes) { <div class="text-xs text-muted-color italic">{{ item.notes }}</div> }
                                <p-tag [value]="item.kitchenStatus" severity="secondary" [style]="{fontSize:'10px'}" class="mt-1" />
                            </div>
                            <div class="text-sm font-semibold">{{ item.lineTotal | number:'1.2-2' }}</div>
                        </div>
                    }
                </div>

                <div class="border-t border-surface-200 dark:border-surface-700 pt-2 flex flex-col gap-1 text-sm">
                    <div class="flex justify-between"><span class="text-muted-color">Sub Total</span><span>{{ o.subTotal | number:'1.2-2' }}</span></div>
                    @if (o.discountAmount) { <div class="flex justify-between"><span class="text-muted-color">Discount</span><span>-{{ o.discountAmount | number:'1.2-2' }}</span></div> }
                    @if (o.serviceChargeAmount) { <div class="flex justify-between"><span class="text-muted-color">Service Charge</span><span>{{ o.serviceChargeAmount | number:'1.2-2' }}</span></div> }
                    @if (o.taxAmount) { <div class="flex justify-between"><span class="text-muted-color">Tax</span><span>{{ o.taxAmount | number:'1.2-2' }}</span></div> }
                    @if (o.vatAmount) { <div class="flex justify-between"><span class="text-muted-color">VAT</span><span>{{ o.vatAmount | number:'1.2-2' }}</span></div> }
                    @if (o.tipAmount) { <div class="flex justify-between"><span class="text-muted-color">Tip</span><span>{{ o.tipAmount | number:'1.2-2' }}</span></div> }
                    <div class="flex justify-between text-base font-bold text-primary"><span>Total</span><span>{{ o.totalAmount | number:'1.2-2' }}</span></div>
                    @if (o.paymentMethod) { <div class="flex justify-between"><span class="text-muted-color">Paid via</span><span>{{ o.paymentMethod }}</span></div> }
                </div>

                <div class="flex flex-wrap items-center gap-2 border-t border-surface-200 dark:border-surface-700 pt-3">
                    <p-button label="Download Receipt" icon="pi pi-download" size="small" [outlined]="true" (onClick)="downloadReceipt(o)" />
                    <p-select [options]="channelOptions" [(ngModel)]="sendChannel" optionLabel="label" optionValue="value" styleClass="w-32" />
                    <input pInputText [(ngModel)]="sendDestination" placeholder="email / phone (optional)" class="w-48" />
                    <p-button label="Send Receipt" icon="pi pi-send" size="small" [loading]="sending()" (onClick)="sendReceipt(o)" />
                    <div class="flex-1"></div>
                    <p-button label="Close" severity="secondary" [outlined]="true" size="small" (onClick)="closed.emit()" />
                </div>
            </div>
        }
    `
})
export class OrderDetailComponent {
    order  = input<OrderDto | null>(null);
    closed = output<void>();

    private orderSvc = inject(OrderService);
    private toast    = inject(ToastService);

    sending = signal(false);
    sendChannel: 'email' | 'sms' | 'whatsapp' = 'email';
    sendDestination = '';

    readonly channelOptions = [
        { label: 'Email',    value: 'email' },
        { label: 'SMS',      value: 'sms' },
        { label: 'WhatsApp', value: 'whatsapp' }
    ];

    addonNames(item: OrderDto['items'][number]): string {
        return item.addons.map(a => a.addonNameSnapshot).join(', ');
    }

    downloadReceipt(order: OrderDto): void {
        this.orderSvc.downloadReceipt(order.id).subscribe({
            next: blob => {
                const url = window.URL.createObjectURL(blob);
                const a = document.createElement('a');
                a.href = url;
                a.download = `receipt-${order.orderNumber}.pdf`;
                a.click();
                window.URL.revokeObjectURL(url);
            },
            error: () => this.toast.error('Failed to download receipt.')
        });
    }

    sendReceipt(order: OrderDto): void {
        this.sending.set(true);
        this.orderSvc.sendReceipt(order.id, { channel: this.sendChannel, destination: this.sendDestination || undefined }).subscribe({
            next: res => {
                this.sending.set(false);
                if (res.success) this.toast.success('Receipt sent.');
                else this.toast.error(res.message);
            },
            error: () => { this.sending.set(false); this.toast.error('Failed to send receipt.'); }
        });
    }
}
