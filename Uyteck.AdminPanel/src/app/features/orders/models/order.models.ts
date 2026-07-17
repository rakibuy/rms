// ============================================================
// order.models.ts – mirrors backend Order DTOs
// ============================================================

export type OrderType   = 'DINE_IN' | 'TAKEAWAY' | 'DELIVERY';
export type OrderStatus = 'DRAFT' | 'PENDING' | 'ACCEPTED' | 'COOKING' | 'READY' | 'DELIVERED' | 'CANCELLED';
export type KitchenItemStatus = 'NEW' | 'ACCEPTED' | 'COOKING' | 'READY';
export type ItemPriority = 'NORMAL' | 'HIGH' | 'URGENT';
export type PaymentStatus = 'UNPAID' | 'PARTIALLY_PAID' | 'PAID' | 'REFUNDED';
export type DiscountType = 'PERCENT' | 'FIXED';

export const ORDER_TYPE_OPTIONS: { label: string; value: OrderType }[] = [
    { label: 'Dine-in',  value: 'DINE_IN' },
    { label: 'Takeaway', value: 'TAKEAWAY' },
    { label: 'Delivery', value: 'DELIVERY' }
];

export const PAYMENT_METHOD_OPTIONS: { label: string; value: string }[] = [
    { label: 'Cash',        value: 'CASH' },
    { label: 'Card',        value: 'CARD' },
    { label: 'bKash',       value: 'BKASH' },
    { label: 'Nagad',       value: 'NAGAD' },
    { label: 'Rocket',      value: 'ROCKET' },
    { label: 'SSLCommerz',  value: 'SSLCOMMERZ' },
    { label: 'Stripe',      value: 'STRIPE' },
    { label: 'PayPal',      value: 'PAYPAL' },
    { label: 'Due',         value: 'DUE' },
    { label: 'Wallet',      value: 'WALLET' }
];

export interface OrderItemAddonDto {
    id: number;
    orderItemId: number;
    addonId: number;
    addonNameSnapshot: string;
    extraPriceSnapshot: number;
}

export interface OrderItemDto {
    id: number;
    orderId: number;
    menuItemId: number;
    menuItemVariantId: number | null;
    menuItemVariantName: string | null;
    menuItemNameSnapshot: string;
    quantity: number;
    unitPrice: number;
    lineTotal: number;
    notes: string | null;
    kitchenStatus: KitchenItemStatus;
    priority: ItemPriority;
    preparationTimeMinutes: number | null;
    createdAt: string | null;
    updatedAt: string | null;
    addons: OrderItemAddonDto[];
}

export interface OrderDto {
    id: number;
    orderNumber: string;
    branchId: number;
    branchName: string | null;
    tableId: number | null;
    tableNumber: string | null;
    customerId: number | null;
    customerDisplayName: string | null;
    orderType: OrderType;
    status: OrderStatus;
    customerName: string | null;
    customerPhone: string | null;
    deliveryAddress: string | null;
    subTotal: number;
    discountAmount: number;
    discountType: DiscountType | null;
    couponCode: string | null;
    serviceChargeAmount: number;
    taxAmount: number;
    vatAmount: number;
    tipAmount: number;
    roundOffAmount: number;
    totalAmount: number;
    paymentMethod: string | null;
    paymentStatus: PaymentStatus;
    notes: string | null;
    createdByUserId: number;
    createdByUserName: string | null;
    createdAt: string | null;
    updatedAt: string | null;
    items: OrderItemDto[];
}

export interface OrderItemInputDto {
    menuItemId: number;
    menuItemVariantId?: number | null;
    quantity: number;
    notes?: string;
    priority: ItemPriority;
    addonIds: number[];
}

export interface CreateOrderDto {
    branchId: number;
    tableId?: number | null;
    orderType: OrderType;
    customerId?: number | null;
    customerName?: string;
    customerPhone?: string;
    deliveryAddress?: string;
    notes?: string;
    discountAmount: number;
    discountType?: DiscountType | null;
    couponCode?: string;
    serviceChargeAmount: number;
    taxAmount: number;
    vatAmount: number;
    tipAmount: number;
    roundOffAmount: number;
    items: OrderItemInputDto[];
}

export type UpdateOrderDto = CreateOrderDto;

export interface OrderFilterDto {
    search?: string;
    branchId?: number | null;
    status?: string | null;
    paymentStatus?: string | null;
    orderType?: string | null;
    sortField?: string;
    sortOrder?: number;
    page: number;
    pageSize: number;
}

export interface UpdateOrderStatusDto {
    status: OrderStatus;
}

export interface UpdateKitchenItemStatusDto {
    status: KitchenItemStatus;
}

export interface CheckoutDto {
    paymentMethod: string;
    amountTendered?: number | null;
}

export interface SplitBillDto {
    orderItemIds: number[];
}

export interface MergeBillDto {
    secondaryOrderId: number;
}

export interface SendReceiptDto {
    channel: 'email' | 'sms' | 'whatsapp';
    destination?: string;
}

// ─── Kitchen Display Screen ─────────────────────────────────────────────────

export interface KitchenTicketDto {
    orderItemId: number;
    orderId: number;
    orderNumber: string;
    orderType: OrderType;
    orderStatus: OrderStatus;
    tableNumber: string | null;
    menuItemNameSnapshot: string;
    menuItemVariantName: string | null;
    quantity: number;
    notes: string | null;
    kitchenStatus: KitchenItemStatus;
    priority: ItemPriority;
    preparationTimeMinutes: number | null;
    createdAt: string | null;
    addons: string[];
}

export interface KitchenQueueDto {
    new: KitchenTicketDto[];
    accepted: KitchenTicketDto[];
    cooking: KitchenTicketDto[];
    ready: KitchenTicketDto[];
}
