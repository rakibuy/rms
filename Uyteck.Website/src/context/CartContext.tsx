'use client';

import {
  createContext,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
  useSyncExternalStore,
  type ReactNode,
} from 'react';
import type { CartLine } from '@/types/cart';

const STORAGE_KEY = 'uyteck-website-cart';

function lineTotal(line: CartLine): number {
  const addonsSum = line.addons.reduce((sum, a) => sum + a.extraPrice, 0);
  return (line.unitPrice + addonsSum) * line.quantity;
}

interface CartContextValue {
  lines: CartLine[];
  /** Branch the cart's items belong to (null when the cart is empty). Adding an item from a
   * different branch than what's already in the cart clears the cart first — a customer can only
   * order from one location at a time. */
  branchId: number | null;
  addLine: (line: Omit<CartLine, 'key'> & { key?: string }) => void;
  incrementLine: (key: string) => void;
  decrementLine: (key: string) => void;
  removeLine: (key: string) => void;
  clearCart: () => void;
  itemCount: number;
  subtotal: number;
  /** True once the client has read the real persisted cart from localStorage (always false during
   * SSR, since localStorage doesn't exist there). Pages should show a loading state until this is
   * true rather than briefly flashing an "empty cart" before the real contents load. */
  isHydrated: boolean;
}

const CartContext = createContext<CartContextValue | null>(null);

function buildKey(line: Pick<CartLine, 'menuItemId' | 'menuItemVariantId' | 'addons' | 'notes'>): string {
  const addonIds = line.addons
    .map((a) => a.id)
    .sort((a, b) => a - b)
    .join(',');
  return [line.menuItemId, line.menuItemVariantId ?? 0, addonIds, (line.notes ?? '').trim()].join('|');
}

/**
 * The cart is modeled as a tiny external store backed by localStorage (subscribed via
 * `useSyncExternalStore`) rather than component `useState` + a hydration `useEffect`. This is the
 * React-idiomatic way to read a browser-only external system without a server/client hydration
 * mismatch and without the "setState synchronously in an effect" anti-pattern that a naive
 * useEffect(() => setLines(...), []) triggers.
 */
let cachedLines: CartLine[] | null = null;
const listeners = new Set<() => void>();

function getSnapshot(): CartLine[] {
  if (cachedLines === null) {
    try {
      const raw = window.localStorage.getItem(STORAGE_KEY);
      cachedLines = raw ? (JSON.parse(raw) as CartLine[]) : [];
    } catch {
      cachedLines = [];
    }
  }
  return cachedLines;
}

// Must return the SAME reference every call — a fresh [] each time makes useSyncExternalStore think
// the snapshot changed on every render, which React reports as an infinite loop.
const EMPTY_CART: CartLine[] = [];
function getServerSnapshot(): CartLine[] {
  return EMPTY_CART;
}

function subscribe(onStoreChange: () => void): () => void {
  listeners.add(onStoreChange);
  return () => listeners.delete(onStoreChange);
}

function commit(next: CartLine[]): void {
  cachedLines = next;
  window.localStorage.setItem(STORAGE_KEY, JSON.stringify(next));
  listeners.forEach((l) => l());
}

export function CartProvider({ children }: { children: ReactNode }) {
  const lines = useSyncExternalStore(subscribe, getSnapshot, getServerSnapshot);

  // `isHydrated` must be false on both the server render AND the client's first (hydrating) render —
  // otherwise React sees a client/server markup mismatch (checking `typeof window` directly does NOT
  // work here: `window` already exists during the client's very first render, before React has
  // reconciled against the server HTML). Flipping a plain useState(false) -> true inside a
  // mount-only useEffect is the standard, hydration-safe way to detect "the first client render has
  // committed" — this isn't syncing external data (that's the store above), just a one-time render
  // guard, which is exactly what effects are for.
  const [isHydrated, setIsHydrated] = useState(false);
  // This is the documented React/Next.js "mounted" flag idiom for detecting a client-only
  // post-hydration render; there's no external system to subscribe to here (it's a one-shot
  // boolean), so the rule's "subscribe instead" guidance doesn't apply.
  // eslint-disable-next-line react-hooks/set-state-in-effect
  useEffect(() => setIsHydrated(true), []);

  const addLine = useCallback((input: Omit<CartLine, 'key'> & { key?: string }) => {
    const key = input.key ?? buildKey(input);
    const prev = getSnapshot();
    // Switching branches: a customer can only have items from one branch in the cart at a time.
    const sameBranch = prev.length === 0 || prev[0].branchId === input.branchId;
    const base = sameBranch ? prev : [];

    const existing = base.find((l) => l.key === key);
    const next = existing
      ? base.map((l) => (l.key === key ? { ...l, quantity: l.quantity + input.quantity } : l))
      : [...base, { ...input, key }];

    commit(next);
  }, []);

  const incrementLine = useCallback((key: string) => {
    commit(getSnapshot().map((l) => (l.key === key ? { ...l, quantity: l.quantity + 1 } : l)));
  }, []);

  const decrementLine = useCallback((key: string) => {
    commit(
      getSnapshot()
        .map((l) => (l.key === key ? { ...l, quantity: l.quantity - 1 } : l))
        .filter((l) => l.quantity > 0),
    );
  }, []);

  const removeLine = useCallback((key: string) => {
    commit(getSnapshot().filter((l) => l.key !== key));
  }, []);

  const clearCart = useCallback(() => commit([]), []);

  const itemCount = useMemo(() => lines.reduce((sum, l) => sum + l.quantity, 0), [lines]);
  const subtotal = useMemo(() => lines.reduce((sum, l) => sum + lineTotal(l), 0), [lines]);
  const branchId = lines[0]?.branchId ?? null;

  const value: CartContextValue = {
    lines,
    branchId,
    addLine,
    incrementLine,
    decrementLine,
    removeLine,
    clearCart,
    itemCount,
    subtotal,
    isHydrated,
  };

  return <CartContext.Provider value={value}>{children}</CartContext.Provider>;
}

export function useCart(): CartContextValue {
  const ctx = useContext(CartContext);
  if (!ctx) throw new Error('useCart must be used within a CartProvider');
  return ctx;
}

export { lineTotal };
