'use client';

import { Suspense, useState } from 'react';
import { useRouter, useSearchParams } from 'next/navigation';
import Link from 'next/link';
import { useCart, lineTotal } from '@/context/CartContext';
import { api, ApiError } from '@/lib/api';
import type { OrderType } from '@/types/api';

function CheckoutForm() {
  const router = useRouter();
  const searchParams = useSearchParams();
  const tableParam = searchParams.get('table');
  const tableId = tableParam ? Number(tableParam) : null;

  const { lines, branchId, subtotal, clearCart, isHydrated } = useCart();

  const [customerName, setCustomerName] = useState('');
  const [customerPhone, setCustomerPhone] = useState('');
  const [couponCode, setCouponCode] = useState('');
  const [orderType] = useState<OrderType>(tableId ? 'DINE_IN' : 'TAKEAWAY');
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [fieldErrors, setFieldErrors] = useState<string[]>([]);

  if (!isHydrated) {
    return <div className="max-w-xl mx-auto px-4 py-24 text-center text-brand-900/50">Loading…</div>;
  }

  if (lines.length === 0) {
    return (
      <div className="max-w-xl mx-auto px-4 py-24 text-center flex flex-col items-center gap-4">
        <h1 className="font-display font-bold text-2xl text-brand-900">Your cart is empty</h1>
        <p className="text-brand-900/60">Add items to your cart before checking out.</p>
        <Link
          href="/menu"
          className="inline-flex items-center gap-2 rounded-full bg-brand-600 px-6 py-3 font-semibold text-white hover:bg-brand-700 transition-colors mt-2"
        >
          Browse Menu
        </Link>
      </div>
    );
  }

  function validate(): string | null {
    if (!customerName.trim()) return 'Please enter your name.';
    if (!customerPhone.trim()) return 'Please enter your phone number.';
    if (orderType === 'DINE_IN' && !tableId) return 'Missing table information for dine-in order.';
    return null;
  }

  async function handlePlaceOrder() {
    setError(null);
    setFieldErrors([]);

    const validationError = validate();
    if (validationError) {
      setError(validationError);
      return;
    }
    if (branchId == null) {
      setError('Your cart is missing branch information. Please go back to the menu and re-add your items.');
      return;
    }

    setSubmitting(true);
    try {
      const confirmation = await api.placeOrder({
        branchId,
        tableId: orderType === 'DINE_IN' ? tableId : null,
        orderType,
        customerName: customerName.trim(),
        customerPhone: customerPhone.trim(),
        couponCode: couponCode.trim() || null,
        items: lines.map((l) => ({
          menuItemId: l.menuItemId,
          menuItemVariantId: l.menuItemVariantId,
          quantity: l.quantity,
          addonIds: l.addons.map((a) => a.id),
          notes: l.notes,
        })),
      });

      clearCart();
      router.push(`/order/${confirmation.id}`);
    } catch (err) {
      if (err instanceof ApiError) {
        setError(err.message);
        setFieldErrors(err.errors);
      } else {
        setError('Something went wrong placing your order. Please try again.');
      }
      setSubmitting(false);
    }
  }

  return (
    <div className="max-w-xl mx-auto px-4 sm:px-6 py-12">
      <h1 className="font-display font-bold text-3xl text-brand-900 mb-2">Checkout</h1>
      <p className="text-brand-900/60 mb-8">
        {orderType === 'DINE_IN' ? `Dine-in order for Table ${tableId}` : 'Takeaway order'}
      </p>

      <div className="rounded-2xl border border-brand-100 bg-white p-5 mb-6">
        <h2 className="font-semibold text-brand-900 mb-3">Order Summary</h2>
        <div className="flex flex-col gap-2 mb-3">
          {lines.map((l) => (
            <div key={l.key} className="flex items-center justify-between text-sm">
              <span className="text-brand-900/80">
                {l.quantity} × {l.menuItemName}
                {l.variantName ? ` (${l.variantName})` : ''}
              </span>
              <span className="text-brand-900/80">{lineTotal(l).toFixed(2)}</span>
            </div>
          ))}
        </div>
        <div className="flex items-center justify-between pt-3 border-t border-brand-100 font-semibold text-brand-900">
          <span>Subtotal</span>
          <span>{subtotal.toFixed(2)}</span>
        </div>
        <p className="text-xs text-brand-900/50 mt-1">
          Final total (including any coupon discount) is confirmed after you place your order.
        </p>
      </div>

      <div className="flex flex-col gap-4">
        <div>
          <label className="block text-sm font-semibold text-brand-900 mb-1">
            Your name <span className="text-red-500">*</span>
          </label>
          <input
            value={customerName}
            onChange={(e) => setCustomerName(e.target.value)}
            placeholder="Full name"
            className="w-full rounded-lg border border-brand-200 px-3 py-2.5 text-sm focus:outline-none focus:ring-2 focus:ring-brand-400"
          />
        </div>
        <div>
          <label className="block text-sm font-semibold text-brand-900 mb-1">
            Phone number <span className="text-red-500">*</span>
          </label>
          <input
            value={customerPhone}
            onChange={(e) => setCustomerPhone(e.target.value)}
            placeholder="e.g. 01700000000"
            className="w-full rounded-lg border border-brand-200 px-3 py-2.5 text-sm focus:outline-none focus:ring-2 focus:ring-brand-400"
          />
        </div>
        <div>
          <label className="block text-sm font-semibold text-brand-900 mb-1">
            Coupon code <span className="font-normal text-brand-900/50">(optional)</span>
          </label>
          <input
            value={couponCode}
            onChange={(e) => setCouponCode(e.target.value)}
            placeholder="Coupon code"
            className="w-full rounded-lg border border-brand-200 px-3 py-2.5 text-sm focus:outline-none focus:ring-2 focus:ring-brand-400 uppercase"
          />
        </div>

        {error && (
          <div className="rounded-lg bg-red-50 border border-red-200 px-4 py-3 text-sm text-red-700">
            <p className="font-medium">{error}</p>
            {fieldErrors.length > 0 && (
              <ul className="list-disc list-inside mt-1">
                {fieldErrors.map((e, i) => (
                  <li key={i}>{e}</li>
                ))}
              </ul>
            )}
          </div>
        )}

        <button
          onClick={handlePlaceOrder}
          disabled={submitting}
          className="w-full rounded-full bg-brand-600 hover:bg-brand-700 disabled:opacity-60 transition-colors text-white font-semibold py-3.5 mt-2"
        >
          {submitting ? 'Placing your order…' : `Place Order · ${subtotal.toFixed(2)}`}
        </button>
      </div>
    </div>
  );
}

export default function CheckoutPage() {
  return (
    <Suspense fallback={<div className="max-w-xl mx-auto px-4 py-24 text-center text-brand-900/50">Loading…</div>}>
      <CheckoutForm />
    </Suspense>
  );
}
