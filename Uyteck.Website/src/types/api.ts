// Mirrors Uyteck.Application.DTOs.Common / DTOs.Public on the backend (Uyteck.WebAPI).
// Keep these in sync with the C# DTOs — see:
//   Uyteck.WebAPI/Uyteck.Application/DTOs/Common/CommonDTO.cs
//   Uyteck.WebAPI/Uyteck.Application/DTOs/Public/PublicMenuDto.cs
//   Uyteck.WebAPI/Uyteck.Application/DTOs/Public/PublicOrderDto.cs

/** Envelope every backend endpoint responds with. */
export interface ApiResponse<T> {
  success: boolean;
  message: string;
  data: T;
  errors: string[];
  timestamp: string;
}

// ── Branches ────────────────────────────────────────────────────────────────

export interface PublicBranch {
  id: number;
  name: string;
  address: string | null;
  phone: string | null;
}

// ── Menu ────────────────────────────────────────────────────────────────────

export interface PublicMenuItemVariant {
  id: number;
  name: string;
  price: number;
  isDefault: boolean;
}

export interface PublicMenuAddon {
  id: number;
  name: string;
  extraPrice: number;
}

export interface PublicMenuItem {
  id: number;
  name: string;
  description: string | null;
  imageUrl: string | null;
  price: number;
  variants: PublicMenuItemVariant[];
  addons: PublicMenuAddon[];
}

export interface PublicMenuCategory {
  id: number;
  name: string;
  description: string | null;
  displayOrder: number;
  items: PublicMenuItem[];
}

export interface PublicMenu {
  branchId: number;
  restaurantName: string;
  logoUrl: string | null;
  address: string | null;
  phone: string | null;
  currency: string | null;
  categories: PublicMenuCategory[];
}

export interface PublicTableInfo {
  tableId: number;
  branchId: number;
  branchName: string;
  tableNumber: string;
  status: string;
}

// ── Orders ──────────────────────────────────────────────────────────────────

export type OrderType = 'DINE_IN' | 'TAKEAWAY';

export interface PublicOrderItemInput {
  menuItemId: number;
  menuItemVariantId: number | null;
  quantity: number;
  addonIds: number[];
  notes: string | null;
}

export interface PlacePublicOrderRequest {
  branchId: number;
  tableId?: number | null;
  orderType: OrderType;
  customerName?: string | null;
  customerPhone?: string | null;
  couponCode?: string | null;
  items: PublicOrderItemInput[];
}

export interface PublicOrderConfirmation {
  id: number;
  orderNumber: string;
  status: string;
  totalAmount: number;
}

export interface PublicOrderStatusItem {
  name: string;
  quantity: number;
  kitchenStatus: string;
}

export interface PublicOrderStatus {
  id: number;
  orderNumber: string;
  status: string;
  paymentStatus: string;
  totalAmount: number;
  items: PublicOrderStatusItem[];
}
