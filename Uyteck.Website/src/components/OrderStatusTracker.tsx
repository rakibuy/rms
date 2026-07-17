'use client';

import { useEffect, useRef, useState } from 'react';
import Link from 'next/link';
import { api, ApiError } from '@/lib/api';
import type { PublicOrderStatus } from '@/types/api';

const TERMINAL_STATUSES = new Set(['DELIVERED', 'CANCELLED']);

const STATUS_COPY: Record<string, { title: string; desc: string; emoji: string }> = {
  DRAFT: { title: 'Order received', desc: 'We’re getting your order ready to send to the kitchen.', emoji: '📝' },
  PENDING: { title: 'Order confirmed', desc: 'Your order has been sent to the kitchen.', emoji: '📨' },
  ACCEPTED: { title: 'Order accepted', desc: 'The kitchen has accepted your order and will start cooking shortly.', emoji: '👍' },
  COOKING: { title: 'Being prepared', desc: 'Your food is being freshly prepared right now.', emoji: '👨‍🍳' },
  READY: { title: 'Ready!', desc: 'Your order is ready for pickup / serving.', emoji: '🔔' },
  DELIVERED: { title: 'Completed', desc: 'Enjoy your meal! Thank you for ordering with us.', emoji: '✅' },
  CANCELLED: { title: 'Order cancelled', desc: 'This order was cancelled.', emoji: '⚠️' },
};

function statusCopy(status: string) {
  return STATUS_COPY[status] ?? { title: status, desc: 'Tracking your order…', emoji: '⏳' };
}

const KITCHEN_STATUS_LABEL: Record<string, string> = {
  NEW: 'Queued',
  ACCEPTED: 'Accepted',
  COOKING: 'Cooking',
  READY: 'Ready',
};

export default function OrderStatusTracker({ orderId }: { orderId: number }) {
  const [status, setStatus] = useState<PublicOrderStatus | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);
  const intervalRef = useRef<ReturnType<typeof setInterval> | null>(null);

  useEffect(() => {
    let cancelled = false;

    async function poll() {
      try {
        const data = await api.getOrderStatus(orderId);
        if (cancelled) return;
        setStatus(data);
        setError(null);
        setLoading(false);

        if (TERMINAL_STATUSES.has(data.status) && intervalRef.current) {
          clearInterval(intervalRef.current);
          intervalRef.current = null;
        }
      } catch (err) {
        if (cancelled) return;
        setLoading(false);
        // Once we already have a good status on screen, don't let a single transient poll failure
        // (e.g. a momentary network blip, or the public-order rate limit if the tab has been open a
        // long time) blank out the page — just keep showing the last-known status and try again on
        // the next tick. Only surface the error state if we've never successfully loaded anything.
        setStatus((prev) => {
          if (!prev) {
            setError(err instanceof ApiError ? err.message : 'Could not load your order status.');
          }
          return prev;
        });
      }
    }

    poll();
    // 7s (not 5s) keeps a single continuously-open confirmation page comfortably under the
    // "public-order" rate-limit policy (10 requests/min/IP) shared with order placement itself —
    // at 5s a lone customer's own polling alone would already exceed 10 req/min.
    intervalRef.current = setInterval(poll, 7000);

    return () => {
      cancelled = true;
      if (intervalRef.current) clearInterval(intervalRef.current);
    };
  }, [orderId]);

  if (loading) {
    return <div className="max-w-xl mx-auto px-4 py-24 text-center text-brand-900/50">Loading your order…</div>;
  }

  if (error && !status) {
    return (
      <div className="max-w-xl mx-auto px-4 py-24 text-center flex flex-col items-center gap-4">
        <h1 className="font-display font-bold text-2xl text-brand-900">Order not found</h1>
        <p className="text-brand-900/60">{error}</p>
        <Link href="/menu" className="text-brand-600 font-semibold hover:text-brand-700">
          Back to menu
        </Link>
      </div>
    );
  }

  if (!status) return null;

  const copy = statusCopy(status.status);
  const isTerminal = TERMINAL_STATUSES.has(status.status);

  return (
    <div className="max-w-xl mx-auto px-4 sm:px-6 py-14">
      <div className="flex flex-col items-center text-center gap-3 mb-8">
        <span className="text-6xl">{copy.emoji}</span>
        <h1 className="font-display font-bold text-2xl text-brand-900">{copy.title}</h1>
        <p className="text-brand-900/60 max-w-sm">{copy.desc}</p>
        <p className="text-sm text-brand-900/50">
          Order <span className="font-semibold text-brand-700">{status.orderNumber}</span>
        </p>
      </div>

      <div className="rounded-2xl border border-brand-100 bg-white p-6">
        <div className="flex items-center justify-between mb-2">
          <span className="text-sm text-brand-900/60">Status</span>
          <span className="text-sm font-semibold text-brand-900">{status.status}</span>
        </div>
        <div className="flex items-center justify-between mb-2">
          <span className="text-sm text-brand-900/60">Payment</span>
          <span className="text-sm font-semibold text-brand-900">{status.paymentStatus}</span>
        </div>
        <div className="flex items-center justify-between pb-4 border-b border-brand-100">
          <span className="text-sm text-brand-900/60">Total</span>
          <span className="font-display font-bold text-lg text-brand-900">{status.totalAmount.toFixed(2)}</span>
        </div>

        {status.items.length > 0 && (
          <div className="pt-4 flex flex-col gap-2">
            {status.items.map((item, i) => (
              <div key={i} className="flex items-center justify-between text-sm">
                <span className="text-brand-900/80">
                  {item.quantity} × {item.name}
                </span>
                <span className="rounded-full bg-brand-50 text-brand-700 px-2.5 py-0.5 text-xs font-medium">
                  {KITCHEN_STATUS_LABEL[item.kitchenStatus] ?? item.kitchenStatus}
                </span>
              </div>
            ))}
          </div>
        )}
      </div>

      <p className="text-xs text-center text-brand-900/40 mt-4">
        {isTerminal ? 'This order is complete.' : 'This page updates automatically every few seconds.'}
      </p>

      <div className="text-center mt-8">
        <Link href="/menu" className="inline-flex items-center gap-2 text-brand-600 font-semibold hover:text-brand-700">
          Place another order
        </Link>
      </div>
    </div>
  );
}
