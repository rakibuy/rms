'use client';

import { useMemo, useState } from 'react';
import type { PublicMenuItem } from '@/types/api';
import { useCart } from '@/context/CartContext';

export default function ItemDetailModal({
  item,
  branchId,
  onClose,
}: {
  item: PublicMenuItem;
  branchId: number;
  onClose: () => void;
}) {
  const { addLine } = useCart();
  const [variantId, setVariantId] = useState<number | null>(
    item.variants.find((v) => v.isDefault)?.id ?? item.variants[0]?.id ?? null,
  );
  const [addonIds, setAddonIds] = useState<Set<number>>(new Set());
  const [quantity, setQuantity] = useState(1);
  const [notes, setNotes] = useState('');
  const [justAdded, setJustAdded] = useState(false);

  const unitPrice = useMemo(() => {
    if (variantId) {
      const v = item.variants.find((v) => v.id === variantId);
      if (v) return v.price;
    }
    return item.price;
  }, [item, variantId]);

  const addonsTotal = useMemo(
    () => item.addons.filter((a) => addonIds.has(a.id)).reduce((sum, a) => sum + a.extraPrice, 0),
    [item.addons, addonIds],
  );

  const lineTotal = (unitPrice + addonsTotal) * quantity;

  function toggleAddon(id: number) {
    setAddonIds((prev) => {
      const next = new Set(prev);
      if (next.has(id)) next.delete(id);
      else next.add(id);
      return next;
    });
  }

  function handleAdd() {
    const variant = item.variants.find((v) => v.id === variantId) ?? null;
    const addons = item.addons
      .filter((a) => addonIds.has(a.id))
      .map((a) => ({ id: a.id, name: a.name, extraPrice: a.extraPrice }));

    addLine({
      branchId,
      menuItemId: item.id,
      menuItemName: item.name,
      imageUrl: item.imageUrl,
      menuItemVariantId: variant?.id ?? null,
      variantName: variant?.name ?? null,
      unitPrice,
      quantity,
      addons,
      notes: notes.trim() || null,
    });

    setJustAdded(true);
    setTimeout(onClose, 550);
  }

  return (
    <div className="fixed inset-0 z-50 flex items-end sm:items-center justify-center">
      <div className="absolute inset-0 bg-brand-950/50" onClick={onClose} />
      <div className="relative bg-white w-full sm:max-w-md sm:rounded-2xl rounded-t-2xl max-h-[88vh] overflow-y-auto shadow-xl">
        <div className="sticky top-0 bg-white border-b border-brand-100 px-5 py-4 flex items-center justify-between">
          <h2 className="font-display font-bold text-lg text-brand-900">{item.name}</h2>
          <button
            onClick={onClose}
            className="w-8 h-8 rounded-full hover:bg-brand-50 flex items-center justify-center text-brand-900/60"
            aria-label="Close"
          >
            ✕
          </button>
        </div>

        <div className="p-5 flex flex-col gap-5">
          {item.description && <p className="text-sm text-brand-900/70">{item.description}</p>}

          {item.variants.length > 0 && (
            <div>
              <label className="block text-sm font-semibold text-brand-900 mb-2">Choose an option</label>
              <div className="flex flex-col gap-2">
                {item.variants.map((variant) => (
                  <label
                    key={variant.id}
                    className="flex items-center gap-3 cursor-pointer rounded-lg border border-brand-100 px-3 py-2 has-checked:border-brand-500 has-checked:bg-brand-50"
                  >
                    <input
                      type="radio"
                      name="variant"
                      checked={variantId === variant.id}
                      onChange={() => setVariantId(variant.id)}
                      className="accent-brand-600"
                    />
                    <span className="flex-1 text-sm text-brand-900">{variant.name}</span>
                    <span className="text-sm text-brand-900/60">{variant.price.toFixed(2)}</span>
                  </label>
                ))}
              </div>
            </div>
          )}

          {item.addons.length > 0 && (
            <div>
              <label className="block text-sm font-semibold text-brand-900 mb-2">Add-ons</label>
              <div className="flex flex-col gap-2">
                {item.addons.map((addon) => (
                  <label
                    key={addon.id}
                    className="flex items-center gap-3 cursor-pointer rounded-lg border border-brand-100 px-3 py-2 has-checked:border-brand-500 has-checked:bg-brand-50"
                  >
                    <input
                      type="checkbox"
                      checked={addonIds.has(addon.id)}
                      onChange={() => toggleAddon(addon.id)}
                      className="accent-brand-600"
                    />
                    <span className="flex-1 text-sm text-brand-900">{addon.name}</span>
                    <span className="text-sm text-brand-900/60">+{addon.extraPrice.toFixed(2)}</span>
                  </label>
                ))}
              </div>
            </div>
          )}

          <div>
            <label className="block text-sm font-semibold text-brand-900 mb-1">
              Special instructions <span className="font-normal text-brand-900/50">(optional)</span>
            </label>
            <textarea
              value={notes}
              onChange={(e) => setNotes(e.target.value)}
              rows={2}
              placeholder="e.g. no onions"
              className="w-full rounded-lg border border-brand-200 px-3 py-2 text-sm focus:outline-none focus:ring-2 focus:ring-brand-400"
            />
          </div>

          <div className="flex items-center justify-between">
            <span className="text-sm font-semibold text-brand-900">Quantity</span>
            <div className="flex items-center gap-3">
              <button
                onClick={() => setQuantity((q) => Math.max(1, q - 1))}
                className="w-8 h-8 rounded-full border border-brand-300 text-brand-700 hover:bg-brand-50"
              >
                −
              </button>
              <span className="w-6 text-center font-semibold">{quantity}</span>
              <button
                onClick={() => setQuantity((q) => Math.min(20, q + 1))}
                className="w-8 h-8 rounded-full border border-brand-300 text-brand-700 hover:bg-brand-50"
              >
                +
              </button>
            </div>
          </div>

          <button
            onClick={handleAdd}
            disabled={justAdded}
            className="w-full rounded-full bg-brand-600 hover:bg-brand-700 disabled:bg-green-600 transition-colors text-white font-semibold py-3.5"
          >
            {justAdded ? 'Added ✓' : `Add to Cart · ${lineTotal.toFixed(2)}`}
          </button>
        </div>
      </div>
    </div>
  );
}
