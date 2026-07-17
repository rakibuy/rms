import { Component, OnDestroy, OnInit, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { TagModule } from 'primeng/tag';
import { InputTextModule } from 'primeng/inputtext';
import { TextareaModule } from 'primeng/textarea';
import { CheckboxModule } from 'primeng/checkbox';
import { RadioButtonModule } from 'primeng/radiobutton';
import { InputNumberModule } from 'primeng/inputnumber';
import { TabsModule } from 'primeng/tabs';
import { ToastModule } from 'primeng/toast';
import { MessageService } from 'primeng/api';

import { PublicMenuService } from '../services/public-menu.service';
import {
    CartLine,
    PublicMenuCategoryDto,
    PublicMenuDto,
    PublicMenuItemDto,
    PublicOrderStatusDto,
    PublicTableInfoDto
} from '../models/public-menu.models';

@Component({
    selector: 'app-public-menu-page',
    standalone: true,
    imports: [
        CommonModule, FormsModule, ButtonModule, DialogModule, TagModule, InputTextModule,
        TextareaModule, CheckboxModule, RadioButtonModule, InputNumberModule, TabsModule, ToastModule
    ],
    providers: [MessageService],
    templateUrl: './public-menu-page.component.html'
})
export class PublicMenuPageComponent implements OnInit, OnDestroy {
    private route = inject(ActivatedRoute);
    private menuSvc = inject(PublicMenuService);
    private toast = inject(MessageService);

    branchId = 0;
    tableId: number | null = null;

    loading = signal(true);
    loadError = signal<string | null>(null);
    menu = signal<PublicMenuDto | null>(null);
    tableInfo = signal<PublicTableInfoDto | null>(null);

    activeCategoryId = signal<number | null>(null);

    // ── Cart ────────────────────────────────────────────────────────────────
    cart = signal<CartLine[]>([]);
    cartOpen = signal(false);
    cartTotal = computed(() => this.cart().reduce((sum, l) => sum + this.lineTotal(l) * 1, 0));
    cartCount = computed(() => this.cart().reduce((sum, l) => sum + l.quantity, 0));

    customerName = '';
    customerPhone = '';
    couponCode = '';
    orderType: 'DINE_IN' | 'TAKEAWAY' = 'DINE_IN';
    placing = signal(false);

    // ── Add-item dialog ────────────────────────────────────────────────────
    showAddItem = false;
    activeItem: PublicMenuItemDto | null = null;
    selectedVariantId: number | null = null;
    selectedAddonIds = new Set<number>();
    itemQuantity = 1;
    itemNotes = '';

    // ── Confirmation / status polling ──────────────────────────────────────
    confirmedOrder = signal<{ id: number; orderNumber: string; status: string; totalAmount: number } | null>(null);
    orderStatus = signal<PublicOrderStatusDto | null>(null);
    private pollHandle: ReturnType<typeof setInterval> | null = null;

    ngOnInit(): void {
        this.branchId = Number(this.route.snapshot.paramMap.get('branchId'));
        const tableParam = this.route.snapshot.queryParamMap.get('table');
        this.tableId = tableParam ? Number(tableParam) : null;

        if (this.tableId) {
            this.orderType = 'DINE_IN';
            this.menuSvc.getTableInfo(this.tableId).subscribe({
                next: res => { if (res.success) this.tableInfo.set(res.data); }
            });
        } else {
            this.orderType = 'TAKEAWAY';
        }

        this.loadMenu();
    }

    ngOnDestroy(): void {
        this.stopPolling();
    }

    private loadMenu(): void {
        this.loading.set(true);
        this.menuSvc.getMenu(this.branchId).subscribe({
            next: res => {
                if (res.success) {
                    this.menu.set(res.data);
                    const first = res.data.categories[0];
                    if (first) this.activeCategoryId.set(first.id);
                } else {
                    this.loadError.set(res.message || 'Menu not found.');
                }
                this.loading.set(false);
            },
            error: () => {
                this.loadError.set('Could not load the menu. Please try again.');
                this.loading.set(false);
            }
        });
    }

    // ── Category tabs ──────────────────────────────────────────────────────

    /** Bridges p-tabs' model()-based [(value)] (string | number | undefined) to the activeCategoryId signal. */
    get activeCategoryTabValue(): number | undefined {
        return this.activeCategoryId() ?? undefined;
    }
    set activeCategoryTabValue(value: string | number | undefined) {
        if (value !== undefined) this.activeCategoryId.set(Number(value));
    }

    addonNames(line: CartLine): string {
        return line.addons.map(a => a.name).join(', ');
    }

    activeCategory(): PublicMenuCategoryDto | null {
        const m = this.menu();
        if (!m) return null;
        return m.categories.find(c => c.id === this.activeCategoryId()) ?? m.categories[0] ?? null;
    }

    // ── Add-item flow ──────────────────────────────────────────────────────

    openAddItem(item: PublicMenuItemDto): void {
        this.activeItem = item;
        this.selectedVariantId = item.variants.find(v => v.isDefault)?.id ?? item.variants[0]?.id ?? null;
        this.selectedAddonIds = new Set<number>();
        this.itemQuantity = 1;
        this.itemNotes = '';
        this.showAddItem = true;
    }

    toggleAddon(addonId: number, checked: boolean): void {
        if (checked) this.selectedAddonIds.add(addonId);
        else this.selectedAddonIds.delete(addonId);
    }

    activeItemUnitPrice(): number {
        if (!this.activeItem) return 0;
        if (this.selectedVariantId) {
            const v = this.activeItem.variants.find(v => v.id === this.selectedVariantId);
            if (v) return v.price;
        }
        return this.activeItem.price;
    }

    activeItemAddonsTotal(): number {
        if (!this.activeItem) return 0;
        return this.activeItem.addons
            .filter(a => this.selectedAddonIds.has(a.id))
            .reduce((sum, a) => sum + a.extraPrice, 0);
    }

    activeItemLineTotal(): number {
        return (this.activeItemUnitPrice() + this.activeItemAddonsTotal()) * this.itemQuantity;
    }

    confirmAddItem(): void {
        if (!this.activeItem) return;

        const variant = this.activeItem.variants.find(v => v.id === this.selectedVariantId) ?? null;
        const addons = this.activeItem.addons
            .filter(a => this.selectedAddonIds.has(a.id))
            .map(a => ({ id: a.id, name: a.name, extraPrice: a.extraPrice }));

        const key = [this.activeItem.id, variant?.id ?? 0, [...this.selectedAddonIds].sort().join(','), this.itemNotes.trim()].join('|');

        this.cart.update(lines => {
            const existing = lines.find(l => l.key === key);
            if (existing) {
                return lines.map(l => l.key === key ? { ...l, quantity: l.quantity + this.itemQuantity } : l);
            }
            const newLine: CartLine = {
                key,
                menuItemId: this.activeItem!.id,
                menuItemName: this.activeItem!.name,
                menuItemVariantId: variant?.id ?? null,
                variantName: variant?.name ?? null,
                unitPrice: this.activeItemUnitPrice(),
                quantity: this.itemQuantity,
                addons,
                notes: this.itemNotes.trim() || null
            };
            return [...lines, newLine];
        });

        this.toast.add({ severity: 'success', summary: 'Added to cart', detail: this.activeItem.name, life: 1800 });
        this.showAddItem = false;
    }

    // ── Cart management ────────────────────────────────────────────────────

    lineTotal(line: CartLine): number {
        const addonsSum = line.addons.reduce((s, a) => s + a.extraPrice, 0);
        return (line.unitPrice + addonsSum) * line.quantity;
    }

    incrementLine(line: CartLine): void {
        this.cart.update(lines => lines.map(l => l.key === line.key ? { ...l, quantity: l.quantity + 1 } : l));
    }

    decrementLine(line: CartLine): void {
        this.cart.update(lines => {
            const updated = lines.map(l => l.key === line.key ? { ...l, quantity: l.quantity - 1 } : l);
            return updated.filter(l => l.quantity > 0);
        });
    }

    removeLine(line: CartLine): void {
        this.cart.update(lines => lines.filter(l => l.key !== line.key));
    }

    openCart(): void {
        this.cartOpen.set(true);
    }

    // ── Place order ─────────────────────────────────────────────────────────

    canPlaceOrder(): boolean {
        if (this.cart().length === 0) return false;
        if (this.orderType === 'DINE_IN' && !this.tableId) return false;
        return true;
    }

    placeOrder(): void {
        if (!this.canPlaceOrder() || this.placing()) return;

        this.placing.set(true);
        this.menuSvc.placeOrder({
            branchId: this.branchId,
            tableId: this.tableId,
            orderType: this.orderType,
            customerName: this.customerName.trim() || null,
            customerPhone: this.customerPhone.trim() || null,
            couponCode: this.couponCode.trim() || null,
            items: this.cart().map(l => ({
                menuItemId: l.menuItemId,
                menuItemVariantId: l.menuItemVariantId,
                quantity: l.quantity,
                addonIds: l.addons.map(a => a.id),
                notes: l.notes
            }))
        }).subscribe({
            next: res => {
                this.placing.set(false);
                if (res.success) {
                    this.confirmedOrder.set(res.data);
                    this.cart.set([]);
                    this.cartOpen.set(false);
                    this.startPolling(res.data.id);
                } else {
                    this.toast.add({ severity: 'error', summary: 'Order failed', detail: res.message, life: 4000 });
                }
            },
            error: err => {
                this.placing.set(false);
                const msg = err?.error?.message || 'Could not place your order. Please try again.';
                this.toast.add({ severity: 'error', summary: 'Order failed', detail: msg, life: 4000 });
            }
        });
    }

    // ── Confirmation status polling ─────────────────────────────────────────

    private startPolling(orderId: number): void {
        this.refreshStatus(orderId);
        this.pollHandle = setInterval(() => this.refreshStatus(orderId), 8000);
    }

    private refreshStatus(orderId: number): void {
        this.menuSvc.getOrderStatus(orderId).subscribe({
            next: res => { if (res.success) this.orderStatus.set(res.data); }
        });
    }

    private stopPolling(): void {
        if (this.pollHandle) {
            clearInterval(this.pollHandle);
            this.pollHandle = null;
        }
    }

    startNewOrder(): void {
        this.stopPolling();
        this.confirmedOrder.set(null);
        this.orderStatus.set(null);
        this.customerName = '';
        this.customerPhone = '';
        this.couponCode = '';
    }

    statusSeverity(status: string): 'success' | 'warn' | 'danger' | 'info' | 'secondary' {
        switch (status) {
            case 'READY':
            case 'DELIVERED': return 'success';
            case 'COOKING':   return 'warn';
            case 'CANCELLED': return 'danger';
            case 'ACCEPTED':
            case 'PENDING':   return 'info';
            default:          return 'secondary';
        }
    }
}
