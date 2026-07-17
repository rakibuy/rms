'use client';

import Image from 'next/image';
import Link from 'next/link';
import { useCart, lineTotal } from '@/context/CartContext';
import { resolveImageUrl } from '@/lib/api';

export default function CartPage() {
  const { lines, incrementLine, decrementLine, removeLine, subtotal, isHydrated } = useCart();

  if (!isHydrated) {
    return <div className="max-w-3xl mx-auto px-4 py-24 text-center text-brand-900/50">Loading your cart…</div>;
  }

  if (lines.length === 0) {
    return (
      <div className="max-w-xl mx-auto px-4 py-24 text-center flex flex-col items-center gap-4">
        <span className="text-5xl">🛒</span>
        <h1 className="font-display font-bold text-2xl text-brand-900">Your cart is empty</h1>
        <p className="text-brand-900/60">Add something delicious from our menu to get started.</p>
        <Link
          href="/menu"
          className="inline-flex items-center gap-2 rounded-full bg-brand-600 px-6 py-3 font-semibold text-white hover:bg-brand-700 transition-colors mt-2"
        >
          Browse Menu
        </Link>
      </div>
    );
  }

  return (
    <div className="max-w-3xl mx-auto px-4 sm:px-6 py-12">
      <h1 className="font-display font-bold text-3xl text-brand-900 mb-8">Your Order</h1>

      <div className="flex flex-col gap-4">
        {lines.map((line) => {
          const image = resolveImageUrl(line.imageUrl);
          return (
            <div
              key={line.key}
              className="flex gap-4 rounded-2xl border border-brand-100 bg-white p-4 items-start"
            >
              <div className="w-16 h-16 rounded-xl bg-brand-50 flex items-center justify-center overflow-hidden shrink-0 relative">
                {image ? (
                  <Image src={image} alt={line.menuItemName} fill sizes="64px" className="object-cover" unoptimized />
                ) : (
                  <span className="text-2xl">🍽️</span>
                )}
              </div>

              <div className="flex-1 min-w-0">
                <p className="font-semibold text-brand-900">{line.menuItemName}</p>
                {line.variantName && <p className="text-xs text-brand-900/60">{line.variantName}</p>}
                {line.addons.length > 0 && (
                  <p className="text-xs text-brand-900/60">+ {line.addons.map((a) => a.name).join(', ')}</p>
                )}
                {line.notes && <p className="text-xs italic text-brand-900/50">Note: {line.notes}</p>}

                <div className="flex items-center gap-3 mt-2">
                  <button
                    onClick={() => decrementLine(line.key)}
                    className="w-7 h-7 rounded-full border border-brand-300 text-brand-700 hover:bg-brand-50 text-sm"
                  >
                    −
                  </button>
                  <span className="w-5 text-center text-sm font-medium">{line.quantity}</span>
                  <button
                    onClick={() => incrementLine(line.key)}
                    className="w-7 h-7 rounded-full border border-brand-300 text-brand-700 hover:bg-brand-50 text-sm"
                  >
                    +
                  </button>
                </div>
              </div>

              <div className="flex flex-col items-end gap-2">
                <span className="font-semibold text-brand-900">{lineTotal(line).toFixed(2)}</span>
                <button
                  onClick={() => removeLine(line.key)}
                  className="text-xs text-red-600 hover:text-red-700 font-medium"
                >
                  Remove
                </button>
              </div>
            </div>
          );
        })}
      </div>

      <div className="mt-8 rounded-2xl bg-brand-50 border border-brand-100 p-5 flex items-center justify-between">
        <span className="font-semibold text-brand-900">Subtotal</span>
        <span className="font-display font-bold text-xl text-brand-900">{subtotal.toFixed(2)}</span>
      </div>
      <p className="text-xs text-brand-900/50 mt-2">
        Taxes, discounts, and any coupon savings are calculated at checkout.
      </p>

      <div className="flex flex-col sm:flex-row gap-3 mt-6">
        <Link
          href="/menu"
          className="flex-1 text-center rounded-full border border-brand-300 text-brand-700 font-semibold py-3.5 hover:bg-brand-50 transition-colors"
        >
          Add More Items
        </Link>
        <Link
          href="/checkout"
          className="flex-1 text-center rounded-full bg-brand-600 text-white font-semibold py-3.5 hover:bg-brand-700 transition-colors"
        >
          Proceed to Checkout
        </Link>
      </div>
    </div>
  );
}
