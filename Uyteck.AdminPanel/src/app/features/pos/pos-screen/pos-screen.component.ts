// ============================================================
// pos-screen.component.ts – Point of Sale screen
// Menu grid + cart/ticket panel + order-type + totals + hold/checkout.
// ============================================================
import { Component, OnInit, inject, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Subject } from 'rxjs';
import { debounceTime, distinctUntilChanged, switchMap } from 'rxjs/operators';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { AutoCompleteModule, AutoCompleteCompleteEvent } from 'primeng/autocomplete';
import { InputNumberModule } from 'primeng/inputnumber';
import { TextareaModule } from 'primeng/textarea';
import { TagModule } from 'primeng/tag';
import { DialogModule } from 'primeng/dialog';
import { CheckboxModule } from 'primeng/checkbox';
import { ToastService } from '@/app/core/services/toast.service';
import { environment } from '@/environments/environment';

import { MenuItemService } from '@/app/features/menu-items/services/menu-item.service';
import { MenuItemDto } from '@/app/features/menu-items/models/menu-item.models';
import { MenuCategoryService } from '@/app/features/menu-categories/services/menu-category.service';
import { MenuCategoryDto } from '@/app/features/menu-categories/models/menu-category.models';
import { AddonService } from '@/app/features/addons/services/addon.service';
import { AddonDto } from '@/app/features/addons/models/addon.models';
import { BranchService } from '@/app/features/branches/services/branch.service';
import { BranchDto } from '@/app/features/branches/models/branch.models';
import { TableService } from '@/app/features/tables/services/table.service';
import { RestaurantTableDto } from '@/app/features/tables/models/table.models';
import { CustomerService } from '@/app/features/customers/services/customer.service';
import { CustomerDto } from '@/app/features/customers/models/customer.models';
import { CouponService } from '@/app/features/coupons/services/coupon.service';
import { CouponValidationResultDto } from '@/app/features/coupons/models/coupon.models';

import { OrderService } from '../../orders/services/order.service';
import {
    OrderDto, OrderItemInputDto, CreateOrderDto, OrderType, ORDER_TYPE_OPTIONS,
    PAYMENT_METHOD_OPTIONS, DiscountType
} from '../../orders/models/order.models';

interface CartLine {
    menuItem: MenuItemDto;
    variantId: number | null;
    variantName: string | null;
    unitPrice: number;
    quantity: number;
    notes: string;
    addonIds: number[];
}

@Component({
    selector: 'app-pos-screen',
    standalone: true,
    imports: [
        CommonModule, FormsModule, ButtonModule, InputTextModule, SelectModule,
        AutoCompleteModule, InputNumberModule, TextareaModule, TagModule, DialogModule, CheckboxModule
    ],
    template: `
        <div class="grid grid-cols-1 lg:grid-cols-3 gap-4 h-full">

            <!-- ─── Menu grid ─────────────────────────────────────────────── -->
            <div class="lg:col-span-2 card p-4 flex flex-col gap-3">
                <div class="flex flex-col sm:flex-row gap-2">
                    <span class="p-input-icon-left flex-1">
                        <input pInputText [(ngModel)]="search" (ngModelChange)="onSearchChange()"
                               placeholder="Search by name or scan SKU/barcode..." class="w-full" />
                    </span>
                    <p-select [options]="branchOptions()" [(ngModel)]="branchId" optionLabel="name" optionValue="id"
                              placeholder="Branch" styleClass="w-full sm:w-48" (onChange)="onBranchChange()" />
                </div>

                <div class="flex gap-2 overflow-x-auto pb-1">
                    <p-button [label]="'All'" size="small"
                              [outlined]="categoryId() !== null" (onClick)="selectCategory(null)" />
                    @for (c of categories(); track c.id) {
                        <p-button [label]="c.name" size="small"
                                  [outlined]="categoryId() !== c.id" (onClick)="selectCategory(c.id)" />
                    }
                </div>

                <div class="flex-1 overflow-y-auto grid grid-cols-2 sm:grid-cols-3 xl:grid-cols-4 gap-3 content-start">
                    @for (item of filteredItems(); track item.id) {
                        <div class="border border-surface-200 dark:border-surface-700 rounded-lg p-2 cursor-pointer hover:border-primary transition-colors bg-surface-0 dark:bg-surface-900"
                             (click)="openAddToCart(item)">
                            <div class="w-full aspect-square rounded-md bg-surface-100 dark:bg-surface-800 mb-2 overflow-hidden flex items-center justify-center">
                                @if (item.imageUrl) {
                                    <img [src]="resolveImageUrl(item.imageUrl)" class="w-full h-full object-cover" />
                                } @else {
                                    <i class="pi pi-image text-2xl text-muted-color"></i>
                                }
                            </div>
                            <div class="text-sm font-medium text-surface-900 dark:text-surface-0 truncate">{{ item.name }}</div>
                            <div class="text-xs text-primary font-semibold">{{ item.price | number:'1.2-2' }}</div>
                            @if (item.availability !== 'AVAILABLE') {
                                <p-tag [value]="item.availability" severity="danger" class="mt-1" [style]="{fontSize: '10px'}" />
                            }
                        </div>
                    }
                    @if (!loadingItems() && filteredItems().length === 0) {
                        <div class="col-span-full text-center text-muted-color py-8">No menu items found.</div>
                    }
                </div>
            </div>

            <!-- ─── Cart / ticket panel ───────────────────────────────────── -->
            <div class="card p-4 flex flex-col gap-3">
                <div class="flex items-center justify-between">
                    <h3 class="text-lg font-semibold text-surface-900 dark:text-surface-0 m-0">Current Order</h3>
                    @if (activeOrder()) {
                        <p-tag [value]="activeOrder()!.orderNumber" severity="info" />
                    }
                </div>

                <p-select [options]="orderTypeOptions" [(ngModel)]="orderType" optionLabel="label" optionValue="value"
                          styleClass="w-full" (onChange)="onOrderTypeChange()" />

                @if (orderType === 'DINE_IN') {
                    <p-select [options]="tableOptions()" [(ngModel)]="tableId" optionLabel="tableNumber" optionValue="id"
                              placeholder="Select table" styleClass="w-full" [showClear]="true" />
                }

                @if (orderType === 'DELIVERY') {
                    <input pInputText [(ngModel)]="deliveryAddress" placeholder="Delivery address" class="w-full" />
                }

                <div>
                    <label class="block text-xs text-muted-color mb-1">Customer (search by phone)</label>
                    @if (selectedCustomer()) {
                        <div class="flex items-center justify-between gap-2 p-2 rounded-border bg-surface-50 dark:bg-surface-800">
                            <div class="text-sm">
                                <div class="font-medium text-surface-900 dark:text-surface-0">{{ selectedCustomer()!.name }}</div>
                                <div class="text-xs text-muted-color">
                                    {{ selectedCustomer()!.phone }} &middot; {{ selectedCustomer()!.loyaltyPoints }} pts
                                    &middot; wallet {{ selectedCustomer()!.walletBalance | number:'1.2-2' }}
                                </div>
                            </div>
                            <p-button icon="pi pi-times" size="small" [text]="true" (onClick)="clearCustomer()" />
                        </div>
                    } @else {
                        <p-autoComplete
                            [(ngModel)]="customerSearchTerm"
                            [suggestions]="customerSuggestions()"
                            (completeMethod)="onCustomerSearch($event)"
                            (onSelect)="onCustomerSelect($event.value)"
                            field="name"
                            placeholder="Search customer by phone..."
                            [minLength]="2"
                            styleClass="w-full"
                            inputStyleClass="w-full"
                            [showEmptyMessage]="true"
                            emptyMessage="No matching customer — order will be a walk-in"
                        >
                            <ng-template let-c pTemplate="item">
                                <div class="text-sm">{{ c.name }} — {{ c.phone }}</div>
                            </ng-template>
                        </p-autoComplete>
                        <div class="grid grid-cols-2 gap-2 mt-2">
                            <input pInputText [(ngModel)]="customerName" placeholder="Walk-in name (optional)" class="w-full" />
                            <input pInputText [(ngModel)]="customerPhone" placeholder="Walk-in phone (optional)" class="w-full" />
                        </div>
                    }
                </div>

                <div class="flex-1 overflow-y-auto min-h-[160px] flex flex-col gap-2 border-t border-b border-surface-200 dark:border-surface-700 py-2">
                    @for (line of cart(); track $index) {
                        <div class="flex items-start justify-between gap-2 text-sm">
                            <div class="flex-1">
                                <div class="font-medium text-surface-900 dark:text-surface-0">
                                    {{ line.menuItem.name }}@if (line.variantName) {<span class="text-muted-color"> ({{ line.variantName }})</span>}
                                </div>
                                @if (line.addonIds.length) {
                                    <div class="text-xs text-muted-color">+ {{ addonNames(line.addonIds) }}</div>
                                }
                                @if (line.notes) {
                                    <div class="text-xs text-muted-color italic">{{ line.notes }}</div>
                                }
                                <div class="flex items-center gap-2 mt-1">
                                    <p-button icon="pi pi-minus" size="small" [text]="true" (onClick)="changeQty(line, -1)" />
                                    <span class="w-6 text-center">{{ line.quantity }}</span>
                                    <p-button icon="pi pi-plus" size="small" [text]="true" (onClick)="changeQty(line, 1)" />
                                    <p-button icon="pi pi-trash" size="small" [text]="true" severity="danger" (onClick)="removeLine($index)" />
                                </div>
                            </div>
                            <div class="text-sm font-semibold text-primary whitespace-nowrap">
                                {{ lineTotal(line) | number:'1.2-2' }}
                            </div>
                        </div>
                    }
                    @if (cart().length === 0) {
                        <div class="text-center text-muted-color py-6 text-sm">Cart is empty — tap a menu item to add it.</div>
                    }
                </div>

                <div class="flex flex-col gap-1">
                    <label class="text-xs text-muted-color">Coupon Code</label>
                    <div class="flex gap-1 items-center">
                        <input pInputText [(ngModel)]="couponCode" (ngModelChange)="onCouponCodeChange()"
                               placeholder="Enter coupon code" class="flex-1 uppercase" />
                        @if (validatingCoupon()) {
                            <i class="pi pi-spin pi-spinner text-muted-color"></i>
                        }
                    </div>
                    @if (couponResult(); as res) {
                        @if (res.isValid) {
                            <small class="text-green-600 text-xs">
                                {{ res.message }} — discount {{ res.discountAmount | number:'1.2-2' }}
                                @if (res.needsManualVerification) { (needs manual POS verification) }
                            </small>
                        } @else {
                            <small class="text-red-500 text-xs">{{ res.message }}</small>
                        }
                    }
                </div>

                <div class="grid grid-cols-2 gap-2 text-sm">
                    <div class="flex flex-col gap-1">
                        <label class="text-xs text-muted-color">Discount</label>
                        <div class="flex gap-1">
                            <p-inputnumber [(ngModel)]="discountAmount" [min]="0" styleClass="flex-1" inputStyleClass="w-full" [disabled]="!!couponResult()?.isValid" />
                            <p-select [options]="discountTypeOptions" [(ngModel)]="discountType" optionLabel="label" optionValue="value" styleClass="w-24" [disabled]="!!couponResult()?.isValid" />
                        </div>
                    </div>
                    <div class="flex flex-col gap-1">
                        <label class="text-xs text-muted-color">Service Charge</label>
                        <p-inputnumber [(ngModel)]="serviceChargeAmount" [min]="0" styleClass="w-full" inputStyleClass="w-full" />
                    </div>
                    <div class="flex flex-col gap-1">
                        <label class="text-xs text-muted-color">Tax</label>
                        <p-inputnumber [(ngModel)]="taxAmount" [min]="0" styleClass="w-full" inputStyleClass="w-full" />
                    </div>
                    <div class="flex flex-col gap-1">
                        <label class="text-xs text-muted-color">VAT</label>
                        <p-inputnumber [(ngModel)]="vatAmount" [min]="0" styleClass="w-full" inputStyleClass="w-full" />
                    </div>
                    <div class="flex flex-col gap-1">
                        <label class="text-xs text-muted-color">Tip</label>
                        <p-inputnumber [(ngModel)]="tipAmount" [min]="0" styleClass="w-full" inputStyleClass="w-full" />
                    </div>
                    <div class="flex flex-col gap-1">
                        <label class="text-xs text-muted-color">Round Off</label>
                        <p-inputnumber [(ngModel)]="roundOffAmount" styleClass="w-full" inputStyleClass="w-full" />
                    </div>
                </div>

                <div class="flex flex-col gap-1 text-sm border-t border-surface-200 dark:border-surface-700 pt-2">
                    <div class="flex justify-between"><span class="text-muted-color">Sub Total</span><span>{{ subTotal() | number:'1.2-2' }}</span></div>
                    <div class="flex justify-between text-lg font-bold text-primary"><span>Total</span><span>{{ grandTotal() | number:'1.2-2' }}</span></div>
                </div>

                <div class="grid grid-cols-2 gap-2 pt-1">
                    <p-button label="Hold" icon="pi pi-save" severity="secondary" [outlined]="true"
                              [disabled]="cart().length === 0 || saving()" [loading]="saving()" (onClick)="holdOrder()" />
                    <p-button label="Send to Kitchen" icon="pi pi-send"
                              [disabled]="cart().length === 0 || saving()" [loading]="saving()" (onClick)="sendToKitchen()" />
                </div>
                <p-button label="Checkout" icon="pi pi-wallet" severity="success" styleClass="w-full"
                          [disabled]="cart().length === 0 || saving()" (onClick)="openCheckout()" />
                @if (activeOrder()) {
                    <p-button label="New Order" icon="pi pi-refresh" [text]="true" styleClass="w-full" (onClick)="resetOrder()" />
                }
            </div>
        </div>

        <!-- ─── Add to cart dialog (variant + addons + qty + notes) ─────────── -->
        <p-dialog [(visible)]="showAddDialog" header="Add Item" [modal]="true" [style]="{width: '420px'}" [draggable]="false">
            @if (showAddDialog && selectedItem) {
                <div class="flex flex-col gap-3">
                    <div class="font-semibold text-surface-900 dark:text-surface-0">{{ selectedItem.name }}</div>

                    @if (selectedItem.variants.length) {
                        <div>
                            <label class="block text-sm font-medium mb-1">Variant</label>
                            <p-select [options]="selectedItem.variants" [(ngModel)]="pickedVariantId"
                                      optionLabel="name" optionValue="id" styleClass="w-full" placeholder="Select variant" />
                        </div>
                    }

                    @if (availableAddons().length) {
                        <div>
                            <label class="block text-sm font-medium mb-1">Add-ons</label>
                            <div class="flex flex-col gap-1 max-h-40 overflow-y-auto">
                                @for (a of availableAddons(); track a.id) {
                                    <label class="flex items-center gap-2 text-sm">
                                        <p-checkbox [(ngModel)]="pickedAddonIds" [value]="a.id" [binary]="false" />
                                        {{ a.name }} <span class="text-muted-color">(+{{ a.extraPrice | number:'1.2-2' }})</span>
                                    </label>
                                }
                            </div>
                        </div>
                    }

                    <div>
                        <label class="block text-sm font-medium mb-1">Quantity</label>
                        <p-inputnumber [(ngModel)]="pickedQuantity" [min]="1" styleClass="w-full" inputStyleClass="w-full" />
                    </div>

                    <div>
                        <label class="block text-sm font-medium mb-1">Notes</label>
                        <textarea pTextarea [(ngModel)]="pickedNotes" rows="2" class="w-full" placeholder="e.g. no onion"></textarea>
                    </div>

                    <div class="flex justify-end gap-2 pt-2">
                        <p-button label="Cancel" severity="secondary" [outlined]="true" (onClick)="showAddDialog = false" />
                        <p-button label="Add to Cart" icon="pi pi-cart-plus" (onClick)="confirmAddToCart()" />
                    </div>
                </div>
            }
        </p-dialog>

        <!-- ─── Checkout dialog ───────────────────────────────────────────── -->
        <p-dialog [(visible)]="showCheckoutDialog" header="Checkout" [modal]="true" [style]="{width: '380px'}" [draggable]="false">
            @if (showCheckoutDialog) {
                <div class="flex flex-col gap-3">
                    <div class="text-2xl font-bold text-primary text-center">{{ grandTotal() | number:'1.2-2' }}</div>
                    <div>
                        <label class="block text-sm font-medium mb-1">Payment Method</label>
                        <p-select [options]="paymentMethodOptions" [(ngModel)]="paymentMethod"
                                  optionLabel="label" optionValue="value" styleClass="w-full" />
                    </div>
                    <div class="flex justify-end gap-2 pt-2">
                        <p-button label="Cancel" severity="secondary" [outlined]="true" (onClick)="showCheckoutDialog = false" />
                        <p-button label="Confirm Payment" icon="pi pi-check" [loading]="saving()" (onClick)="confirmCheckout()" />
                    </div>
                </div>
            }
        </p-dialog>
    `
})
export class PosScreenComponent implements OnInit {
    private menuItemSvc  = inject(MenuItemService);
    private categorySvc  = inject(MenuCategoryService);
    private addonSvc     = inject(AddonService);
    private branchSvc    = inject(BranchService);
    private tableSvc     = inject(TableService);
    private orderSvc     = inject(OrderService);
    private customerSvc  = inject(CustomerService);
    private couponSvc    = inject(CouponService);
    private toast        = inject(ToastService);

    readonly orderTypeOptions = ORDER_TYPE_OPTIONS;
    readonly paymentMethodOptions = PAYMENT_METHOD_OPTIONS;
    readonly discountTypeOptions: { label: string; value: DiscountType }[] = [
        { label: '%', value: 'PERCENT' },
        { label: 'Flat', value: 'FIXED' }
    ];

    allItems     = signal<MenuItemDto[]>([]);
    loadingItems = signal(true);
    categories   = signal<MenuCategoryDto[]>([]);
    addons       = signal<AddonDto[]>([]);
    branchOptions = signal<BranchDto[]>([]);
    tableOptions  = signal<RestaurantTableDto[]>([]);

    search = '';
    categoryId = signal<number | null>(null);
    branchId: number | null = null;

    cart = signal<CartLine[]>([]);
    activeOrder = signal<OrderDto | null>(null);
    saving = signal(false);

    orderType: OrderType = 'DINE_IN';
    tableId: number | null = null;
    deliveryAddress = '';
    customerName = '';
    customerPhone = '';

    // ─── Customer search-and-select ─────────────────────────────────────────
    selectedCustomer = signal<CustomerDto | null>(null);
    customerSearchTerm = '';
    customerSuggestions = signal<CustomerDto[]>([]);

    // ─── Coupon live validation ──────────────────────────────────────────────
    couponCode = '';
    couponResult = signal<CouponValidationResultDto | null>(null);
    validatingCoupon = signal(false);
    private couponSearch$ = new Subject<string>();

    discountAmount = 0;
    discountType: DiscountType | null = null;
    serviceChargeAmount = 0;
    taxAmount = 0;
    vatAmount = 0;
    tipAmount = 0;
    roundOffAmount = 0;

    showAddDialog = false;
    selectedItem: MenuItemDto | null = null;
    pickedVariantId: number | null = null;
    pickedAddonIds: number[] = [];
    pickedQuantity = 1;
    pickedNotes = '';

    showCheckoutDialog = false;
    paymentMethod = 'CASH';

    filteredItems = computed(() => {
        const term = this.search.trim().toLowerCase();
        const cat = this.categoryId();
        return this.allItems().filter(i => {
            if (cat !== null && i.categoryId !== cat) return false;
            if (!term) return true;
            return i.name.toLowerCase().includes(term) || (i.sku ?? '').toLowerCase().includes(term);
        });
    });

    availableAddons = computed(() => this.addons().filter(a => a.isActive));

    ngOnInit(): void {
        this.loadBranches();
        this.loadCategories();
        this.loadItems();
        this.loadAddons();

        // Debounced live coupon validation — fires 400ms after typing stops.
        this.couponSearch$.pipe(
            debounceTime(400),
            distinctUntilChanged(),
            switchMap(code => {
                if (!code || !this.branchId) return [];
                this.validatingCoupon.set(true);
                return this.couponSvc.validate({
                    code,
                    branchId: this.branchId,
                    subTotal: this.subTotal(),
                    customerId: this.selectedCustomer()?.id ?? null
                });
            })
        ).subscribe({
            next: res => {
                this.validatingCoupon.set(false);
                if (res.success) this.couponResult.set(res.data);
            },
            error: () => this.validatingCoupon.set(false)
        });
    }

    // ─── Customer search-and-select ─────────────────────────────────────────

    onCustomerSearch(event: AutoCompleteCompleteEvent): void {
        const phone = (event.query ?? '').trim();
        if (phone.length < 2) { this.customerSuggestions.set([]); return; }
        this.customerSvc.searchByPhone(phone).subscribe({
            next: res => { if (res.success) this.customerSuggestions.set(res.data); }
        });
    }

    onCustomerSelect(customer: CustomerDto): void {
        this.selectedCustomer.set(customer);
        this.customerSearchTerm = '';
        this.customerName = customer.name;
        this.customerPhone = customer.phone;
        // Re-validate any pending coupon now that a customer is attached (per-customer usage limits depend on it).
        if (this.couponCode) this.couponSearch$.next(this.couponCode.trim().toUpperCase());
    }

    clearCustomer(): void {
        this.selectedCustomer.set(null);
        this.customerName = '';
        this.customerPhone = '';
    }

    // ─── Coupon live validation ──────────────────────────────────────────────

    onCouponCodeChange(): void {
        const code = (this.couponCode ?? '').trim().toUpperCase();
        this.couponCode = code;
        if (!code) { this.couponResult.set(null); return; }
        this.couponSearch$.next(code);
    }

    private loadBranches(): void {
        this.branchSvc.getAll().subscribe({
            next: res => {
                if (res.success) {
                    this.branchOptions.set(res.data);
                    if (!this.branchId && res.data.length) {
                        this.branchId = res.data[0].id;
                        this.loadTables();
                    }
                }
            }
        });
    }

    private loadCategories(): void {
        this.categorySvc.getAll().subscribe({ next: res => { if (res.success) this.categories.set(res.data); } });
    }

    private loadItems(): void {
        this.loadingItems.set(true);
        this.menuItemSvc.getAll().subscribe({
            next: res => { if (res.success) this.allItems.set(res.data); this.loadingItems.set(false); },
            error: () => this.loadingItems.set(false)
        });
    }

    private loadAddons(): void {
        this.addonSvc.getAll().subscribe({ next: res => { if (res.success) this.addons.set(res.data); } });
    }

    private loadTables(): void {
        if (!this.branchId) { this.tableOptions.set([]); return; }
        this.tableSvc.getPaged({ page: 1, pageSize: 200, branchId: this.branchId, status: 'AVAILABLE' }).subscribe({
            next: res => { if (res.success) this.tableOptions.set(res.data.items); }
        });
    }

    onBranchChange(): void { this.tableId = null; this.loadTables(); }
    onSearchChange(): void { /* computed handles filtering */ }
    onOrderTypeChange(): void { if (this.orderType !== 'DINE_IN') this.tableId = null; }

    selectCategory(id: number | null): void { this.categoryId.set(id); }

    resolveImageUrl(url: string): string {
        return url.startsWith('http') ? url : `${environment.apiBaseUrl.replace('/api', '')}${url}`;
    }

    addonNames(ids: number[]): string {
        return this.addons().filter(a => ids.includes(a.id)).map(a => a.name).join(', ');
    }

    // ─── Add to cart flow ───────────────────────────────────────────────────

    openAddToCart(item: MenuItemDto): void {
        this.selectedItem = item;
        this.pickedVariantId = item.variants.find(v => v.isDefault)?.id ?? (item.variants[0]?.id ?? null);
        this.pickedAddonIds = [];
        this.pickedQuantity = 1;
        this.pickedNotes = '';
        this.showAddDialog = true;
    }

    confirmAddToCart(): void {
        if (!this.selectedItem) return;
        const item = this.selectedItem;
        const variant = item.variants.find(v => v.id === this.pickedVariantId) ?? null;

        this.cart.update(lines => [...lines, {
            menuItem: item,
            variantId: variant?.id ?? null,
            variantName: variant?.name ?? null,
            unitPrice: variant ? variant.price : item.price,
            quantity: this.pickedQuantity,
            notes: this.pickedNotes,
            addonIds: [...this.pickedAddonIds]
        }]);

        this.showAddDialog = false;
    }

    lineTotal(line: CartLine): number {
        const addonsTotal = this.addons().filter(a => line.addonIds.includes(a.id)).reduce((s, a) => s + a.extraPrice, 0);
        return (line.unitPrice + addonsTotal) * line.quantity;
    }

    changeQty(line: CartLine, delta: number): void {
        this.cart.update(lines => lines.map(l => l === line ? { ...l, quantity: Math.max(1, l.quantity + delta) } : l));
    }

    removeLine(index: number): void {
        this.cart.update(lines => lines.filter((_, i) => i !== index));
    }

    subTotal = computed(() => this.cart().reduce((s, l) => s + this.lineTotal(l), 0));

    grandTotal = computed(() => {
        const sub = this.subTotal();
        const couponResult = this.couponResult();
        const discount = couponResult?.isValid
            ? couponResult.discountAmount
            : this.discountType === 'PERCENT'
                ? Math.round(sub * (this.discountAmount / 100) * 100) / 100
                : this.discountType === 'FIXED' ? this.discountAmount : 0;
        const total = sub - Math.min(discount, sub) + this.serviceChargeAmount + this.taxAmount
            + this.vatAmount + this.tipAmount + this.roundOffAmount;
        return Math.max(0, Math.round(total * 100) / 100);
    });

    // ─── Build DTO / persistence ────────────────────────────────────────────

    private buildDto(): CreateOrderDto | null {
        if (!this.branchId) { this.toast.error('Select a branch first.'); return null; }
        if (this.orderType === 'DINE_IN' && !this.tableId) { this.toast.error('Select a table for dine-in orders.'); return null; }

        const items: OrderItemInputDto[] = this.cart().map(l => ({
            menuItemId: l.menuItem.id,
            menuItemVariantId: l.variantId,
            quantity: l.quantity,
            notes: l.notes || undefined,
            priority: 'NORMAL',
            addonIds: l.addonIds
        }));

        return {
            branchId: this.branchId,
            tableId: this.orderType === 'DINE_IN' ? this.tableId : null,
            orderType: this.orderType,
            customerId: this.selectedCustomer()?.id ?? null,
            customerName: this.customerName || undefined,
            customerPhone: this.customerPhone || undefined,
            deliveryAddress: this.orderType === 'DELIVERY' ? this.deliveryAddress || undefined : undefined,
            discountAmount: this.discountAmount,
            discountType: this.discountType,
            couponCode: this.couponResult()?.isValid ? this.couponCode : undefined,
            serviceChargeAmount: this.serviceChargeAmount,
            taxAmount: this.taxAmount,
            vatAmount: this.vatAmount,
            tipAmount: this.tipAmount,
            roundOffAmount: this.roundOffAmount,
            items
        };
    }

    private saveOrder(after: (order: OrderDto) => void): void {
        const dto = this.buildDto();
        if (!dto) return;

        this.saving.set(true);
        const existing = this.activeOrder();
        const req = existing
            ? this.orderSvc.updateDraft(existing.id, dto)
            : this.orderSvc.createDraft(dto);

        req.subscribe({
            next: res => {
                this.saving.set(false);
                if (res.success) {
                    this.activeOrder.set(res.data);
                    after(res.data);
                } else {
                    this.toast.error(res.message);
                }
            },
            error: () => { this.saving.set(false); this.toast.error('Operation failed.'); }
        });
    }

    holdOrder(): void {
        this.saveOrder(() => this.toast.success('Order held as draft.'));
    }

    sendToKitchen(): void {
        this.saveOrder(order => {
            this.orderSvc.sendToKitchen(order.id).subscribe({
                next: res => {
                    if (res.success) {
                        this.toast.success(`Order ${order.orderNumber} sent to kitchen.`);
                        this.resetOrder();
                    } else {
                        this.toast.error(res.message);
                    }
                },
                error: () => this.toast.error('Failed to send to kitchen.')
            });
        });
    }

    openCheckout(): void {
        this.saveOrder(() => { this.showCheckoutDialog = true; });
    }

    confirmCheckout(): void {
        const order = this.activeOrder();
        if (!order) return;

        this.saving.set(true);
        this.orderSvc.checkout(order.id, { paymentMethod: this.paymentMethod }).subscribe({
            next: res => {
                this.saving.set(false);
                if (res.success) {
                    this.toast.success(`Order ${order.orderNumber} paid successfully.`);
                    this.showCheckoutDialog = false;
                    window.open(this.orderSvc.getReceiptUrl(order.id), '_blank');
                    this.resetOrder();
                } else {
                    this.toast.error(res.message);
                }
            },
            error: (err) => {
                this.saving.set(false);
                this.toast.error(err?.error?.message ?? 'Checkout failed.');
            }
        });
    }

    resetOrder(): void {
        this.cart.set([]);
        this.activeOrder.set(null);
        this.tableId = null;
        this.deliveryAddress = '';
        this.customerName = '';
        this.customerPhone = '';
        this.selectedCustomer.set(null);
        this.customerSearchTerm = '';
        this.customerSuggestions.set([]);
        this.couponCode = '';
        this.couponResult.set(null);
        this.discountAmount = 0;
        this.discountType = null;
        this.serviceChargeAmount = 0;
        this.taxAmount = 0;
        this.vatAmount = 0;
        this.tipAmount = 0;
        this.roundOffAmount = 0;
        this.loadTables();
    }
}
