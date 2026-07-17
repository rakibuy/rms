// ============================================================
// kds-screen.component.ts – Kitchen Display Screen (kanban board)
// New / Accepted / Cooking / Ready columns. Auto-refreshes on
// SignalR "OrderUpdated" push, plus a polling fallback.
// ============================================================
import { Component, OnInit, OnDestroy, inject, signal, effect } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { SelectModule } from 'primeng/select';
import { TagModule } from 'primeng/tag';
import { ToastService } from '@/app/core/services/toast.service';
import { NotificationService } from '@/app/core/services/notification.service';
import { BranchService } from '@/app/features/branches/services/branch.service';
import { BranchDto } from '@/app/features/branches/models/branch.models';
import { OrderService } from '../../orders/services/order.service';
import { KitchenQueueDto, KitchenTicketDto, KitchenItemStatus } from '../../orders/models/order.models';

@Component({
    selector: 'app-kds-screen',
    standalone: true,
    imports: [CommonModule, FormsModule, ButtonModule, SelectModule, TagModule],
    template: `
        <div class="flex flex-col gap-3 h-full">
            <div class="flex items-center justify-between">
                <h2 class="text-xl font-semibold text-surface-900 dark:text-surface-0 m-0">Kitchen Display</h2>
                <div class="flex items-center gap-2">
                    <p-select [options]="branchOptions()" [(ngModel)]="branchId" optionLabel="name" optionValue="id"
                              placeholder="Branch" styleClass="w-48" (onChange)="reload()" />
                    <p-button icon="pi pi-refresh" [text]="true" (onClick)="reload()" [loading]="loading()" />
                </div>
            </div>

            <div class="grid grid-cols-1 sm:grid-cols-2 xl:grid-cols-4 gap-3 flex-1 overflow-hidden">
                @for (col of columns; track col.status) {
                    <div class="card p-3 flex flex-col gap-2 overflow-hidden">
                        <div class="flex items-center justify-between">
                            <h3 class="text-sm font-semibold m-0" [class]="col.textClass">{{ col.label }}</h3>
                            <span class="text-xs rounded-full px-2 py-0.5 bg-surface-100 dark:bg-surface-800">{{ ticketsFor(col.status).length }}</span>
                        </div>
                        <div class="flex-1 overflow-y-auto flex flex-col gap-2">
                            @for (t of ticketsFor(col.status); track t.orderItemId) {
                                <div class="rounded-md border border-surface-200 dark:border-surface-700 p-2 bg-surface-0 dark:bg-surface-900">
                                    <div class="flex items-center justify-between">
                                        <span class="text-xs font-semibold text-primary">{{ t.orderNumber }}</span>
                                        @if (t.priority !== 'NORMAL') {
                                            <p-tag [value]="t.priority" [severity]="t.priority === 'URGENT' ? 'danger' : 'warn'" [style]="{fontSize:'10px'}" />
                                        }
                                    </div>
                                    <div class="text-sm font-medium text-surface-900 dark:text-surface-0 mt-1">
                                        {{ t.quantity }} x {{ t.menuItemNameSnapshot }}
                                        @if (t.menuItemVariantName) {<span class="text-muted-color"> ({{ t.menuItemVariantName }})</span>}
                                    </div>
                                    @if (t.addons.length) {
                                        <div class="text-xs text-muted-color">+ {{ t.addons.join(', ') }}</div>
                                    }
                                    @if (t.notes) {
                                        <div class="text-xs text-muted-color italic">{{ t.notes }}</div>
                                    }
                                    <div class="flex items-center justify-between mt-2 text-xs text-muted-color">
                                        <span>{{ t.orderType }}@if (t.tableNumber) { &middot; Table {{ t.tableNumber }} }</span>
                                        @if (t.preparationTimeMinutes) { <span>{{ t.preparationTimeMinutes }} min</span> }
                                    </div>
                                    @if (nextStatus(t.kitchenStatus); as next) {
                                        <p-button [label]="'Move to ' + nextLabel(next)" size="small" styleClass="w-full mt-2"
                                                  (onClick)="advance(t, next)" />
                                    }
                                </div>
                            }
                            @if (ticketsFor(col.status).length === 0) {
                                <div class="text-center text-xs text-muted-color py-6">No tickets</div>
                            }
                        </div>
                    </div>
                }
            </div>
        </div>
    `
})
export class KdsScreenComponent implements OnInit, OnDestroy {
    private orderSvc  = inject(OrderService);
    private branchSvc = inject(BranchService);
    private toast     = inject(ToastService);
    private notifSvc  = inject(NotificationService);

    branchOptions = signal<BranchDto[]>([]);
    branchId: number | null = null;
    loading = signal(false);
    queue = signal<KitchenQueueDto>({ new: [], accepted: [], cooking: [], ready: [] });

    private pollHandle: ReturnType<typeof setInterval> | null = null;
    private lastSeenNotificationCount = 0;

    readonly columns: { status: KitchenItemStatus; label: string; textClass: string }[] = [
        { status: 'NEW',      label: 'New',      textClass: 'text-surface-700 dark:text-surface-200' },
        { status: 'ACCEPTED', label: 'Accepted', textClass: 'text-blue-500' },
        { status: 'COOKING',  label: 'Cooking',  textClass: 'text-orange-500' },
        { status: 'READY',    label: 'Ready',    textClass: 'text-green-600' }
    ];

    constructor() {
        // Auto-refresh whenever a new "OrderUpdated" push arrives via SignalR.
        effect(() => {
            const notifications = this.notifSvc.notifications();
            if (notifications.length > this.lastSeenNotificationCount) {
                this.lastSeenNotificationCount = notifications.length;
                const latest = notifications[0];
                if (latest?.title === 'OrderUpdated') {
                    this.reload();
                }
            }
        });
    }

    ngOnInit(): void {
        this.loadBranches();
        // Polling fallback every 15s in case the SignalR push is missed.
        this.pollHandle = setInterval(() => this.reload(), 15000);
    }

    ngOnDestroy(): void {
        if (this.pollHandle) clearInterval(this.pollHandle);
    }

    private loadBranches(): void {
        this.branchSvc.getAll().subscribe({
            next: res => {
                if (res.success) {
                    this.branchOptions.set(res.data);
                    if (!this.branchId && res.data.length) {
                        this.branchId = res.data[0].id;
                        this.reload();
                    }
                }
            }
        });
    }

    reload(): void {
        if (!this.branchId) return;
        this.loading.set(true);
        this.orderSvc.getKitchenQueue(this.branchId).subscribe({
            next: res => {
                if (res.success) this.queue.set(res.data);
                this.loading.set(false);
            },
            error: () => this.loading.set(false)
        });
    }

    ticketsFor(status: KitchenItemStatus): KitchenTicketDto[] {
        switch (status) {
            case 'NEW':      return this.queue().new;
            case 'ACCEPTED': return this.queue().accepted;
            case 'COOKING':  return this.queue().cooking;
            case 'READY':    return this.queue().ready;
        }
    }

    nextStatus(current: KitchenItemStatus): KitchenItemStatus | null {
        switch (current) {
            case 'NEW':      return 'ACCEPTED';
            case 'ACCEPTED': return 'COOKING';
            case 'COOKING':  return 'READY';
            case 'READY':    return null;
        }
    }

    nextLabel(status: KitchenItemStatus): string {
        return this.columns.find(c => c.status === status)?.label ?? status;
    }

    advance(ticket: KitchenTicketDto, next: KitchenItemStatus): void {
        this.orderSvc.updateKitchenItemStatus(ticket.orderId, ticket.orderItemId, { status: next }).subscribe({
            next: res => {
                if (res.success) {
                    this.toast.success(`${ticket.menuItemNameSnapshot} → ${this.nextLabel(next)}`);
                    this.reload();
                } else {
                    this.toast.error(res.message);
                }
            },
            error: () => this.toast.error('Failed to update kitchen status.')
        });
    }
}
