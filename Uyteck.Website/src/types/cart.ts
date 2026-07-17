/** One line in the customer's cart — resolved to concrete names/prices at add-time for display,
 * mirroring the CartLine shape used by Uyteck.AdminPanel's public-menu feature. */
export interface CartLineAddon {
  id: number;
  name: string;
  extraPrice: number;
}

export interface CartLine {
  /** Client-side unique key: menuItemId + variantId + sorted addonIds + notes. Lines that resolve to
   * the same key are merged (quantity summed) rather than duplicated. */
  key: string;
  branchId: number;
  menuItemId: number;
  menuItemName: string;
  imageUrl: string | null;
  menuItemVariantId: number | null;
  variantName: string | null;
  unitPrice: number;
  quantity: number;
  addons: CartLineAddon[];
  notes: string | null;
}
