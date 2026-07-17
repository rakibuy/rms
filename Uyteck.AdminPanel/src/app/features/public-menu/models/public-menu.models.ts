// Mirrors Uyteck.Application.DTOs.Public.* on the backend.

export interface PublicMenuItemVariantDto {
    id: number;
    name: string;
    price: number;
    isDefault: boolean;
}

export interface PublicMenuAddonDto {
    id: number;
    name: string;
    extraPrice: number;
}

export interface PublicMenuItemDto {
    id: number;
    name: string;
    description: string | null;
    imageUrl: string | null;
    price: number;
    variants: PublicMenuItemVariantDto[];
    addons: PublicMenuAddonDto[];
}

export interface PublicMenuCategoryDto {
    id: number;
    name: string;
    description: string | null;
    displayOrder: number;
    items: PublicMenuItemDto[];
}

export interface PublicMenuDto {
    branchId: number;
    restaurantName: string;
    logoUrl: string | null;
    address: string | null;
    phone: string | null;
    currency: string | null;
    categories: PublicMenuCategoryDto[];
}

export interface PublicTableInfoDto {
    tableId: number;
    branchId: number;
    branchName: string;
    tableNumber: string;
    status: string;
}

// ── Cart / order placement ─────────────────────────────────────────────────

export interface CartLineAddon {
    id: number;
    name: string;
    extraPrice: number;
}

/** One line in the customer's cart — resolved to concrete names/prices at add-time for display. */
export interface CartLine {
    key: string; // client-side unique key (menuItemId + variantId + sorted addonIds + notes)
    menuItemId: number;
    menuItemName: string;
    menuItemVariantId: number | null;
    variantName: string | null;
    unitPrice: number;
    quantity: number;
    addons: CartLineAddon[];
    notes: string | null;
}

export interface PublicOrderItemInputDto {
    menuItemId: number;
    menuItemVariantId: number | null;
    quantity: number;
    addonIds: number[];
    notes: string | null;
}

export interface PlacePublicOrderDto {
    branchId: number;
    tableId: number | null;
    orderType: 'DINE_IN' | 'TAKEAWAY';
    customerName: string | null;
    customerPhone: string | null;
    couponCode: string | null;
    items: PublicOrderItemInputDto[];
}

export interface PublicOrderConfirmationDto {
    id: number;
    orderNumber: string;
    status: string;
    totalAmount: number;
}

export interface PublicOrderStatusItemDto {
    name: string;
    quantity: number;
    kitchenStatus: string;
}

export interface PublicOrderStatusDto {
    id: number;
    orderNumber: string;
    status: string;
    paymentStatus: string;
    totalAmount: number;
    items: PublicOrderStatusItemDto[];
}
