'use client';

import { useMemo, useState } from 'react';
import { useRouter } from 'next/navigation';
import type { PublicMenu, PublicMenuItem } from '@/types/api';
import { useCart } from '@/context/CartContext';
import ItemDetailModal from './ItemDetailModal';
import MenuItemCard from './MenuItemCard';

export default function MenuBrowser({ menu, tableId }: { menu: PublicMenu; tableId: number | null }) {
  const router = useRouter();
  const { itemCount, subtotal } = useCart();
  const categories = useMemo(() => menu.categories.filter((c) => c.items.length > 0), [menu.categories]);
  const [activeCategoryId, setActiveCategoryId] = useState<number | null>(categories[0]?.id ?? null);
  const [activeItem, setActiveItem] = useState<PublicMenuItem | null>(null);

  const activeCategory = categories.find((c) => c.id === activeCategoryId) ?? categories[0] ?? null;

  return (
    <div className="pb-28">
      {/* ── Restaurant header ───────────────────────────────────────────── */}
      <div className="bg-brand-950 text-cream-50">
        <div className="max-w-6xl mx-auto px-4 sm:px-6 py-8 flex items-center gap-4">
          <span className="w-14 h-14 rounded-full bg-brand-600 flex items-center justify-center font-display font-bold text-2xl shrink-0">
            {menu.restaurantName.charAt(0)}
          </span>
          <div>
            <h1 className="font-display font-bold text-2xl">{menu.restaurantName}</h1>
            <p className="text-cream-100/70 text-sm">
              {tableId ? 'Ordering for your table' : 'Takeaway order'}
              {menu.address ? ` · ${menu.address}` : ''}
            </p>
          </div>
        </div>
      </div>

      {/* ── Category tabs ────────────────────────────────────────────────── */}
      <div className="sticky top-16 z-20 bg-cream-50/95 backdrop-blur border-b border-brand-200/60">
        <div className="max-w-6xl mx-auto px-4 sm:px-6 py-3 flex gap-2 overflow-x-auto">
          {categories.map((cat) => (
            <button
              key={cat.id}
              onClick={() => setActiveCategoryId(cat.id)}
              className={`whitespace-nowrap rounded-full px-4 py-2 text-sm font-semibold transition-colors ${
                cat.id === activeCategory?.id
                  ? 'bg-brand-600 text-white'
                  : 'bg-white text-brand-900/70 border border-brand-200 hover:border-brand-400'
              }`}
            >
              {cat.name}
            </button>
          ))}
        </div>
      </div>

      {/* ── Item grid ─────────────────────────────────────────────────────── */}
      <div className="max-w-6xl mx-auto px-4 sm:px-6 py-8">
        {activeCategory?.description && (
          <p className="text-brand-900/60 text-sm mb-4">{activeCategory.description}</p>
        )}
        <div className="grid sm:grid-cols-2 lg:grid-cols-3 gap-4">
          {(activeCategory?.items ?? []).map((item) => (
            <MenuItemCard key={item.id} item={item} onSelect={() => setActiveItem(item)} />
          ))}
          {(activeCategory?.items.length ?? 0) === 0 && (
            <p className="col-span-full text-center text-brand-900/50 py-12">No items in this category.</p>
          )}
        </div>
      </div>

      {/* ── Sticky view-cart bar ─────────────────────────────────────────── */}
      {itemCount > 0 && (
        <div className="fixed bottom-0 left-0 right-0 z-20 p-3 bg-white border-t border-brand-200 shadow-[0_-4px_16px_rgba(0,0,0,0.06)]">
          <div className="max-w-6xl mx-auto">
            <button
              onClick={() => router.push('/cart')}
              className="w-full rounded-full bg-brand-600 hover:bg-brand-700 transition-colors text-white font-semibold py-3.5 flex items-center justify-center gap-2"
            >
              View Cart · {itemCount} item{itemCount === 1 ? '' : 's'} · {menu.currency ?? ''}{' '}
              {subtotal.toFixed(2)}
            </button>
          </div>
        </div>
      )}

      {activeItem && (
        <ItemDetailModal
          item={activeItem}
          branchId={menu.branchId}
          onClose={() => setActiveItem(null)}
        />
      )}
    </div>
  );
}
