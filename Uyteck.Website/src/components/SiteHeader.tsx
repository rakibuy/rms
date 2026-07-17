'use client';

import Link from 'next/link';
import { useCart } from '@/context/CartContext';

export default function SiteHeader() {
  const { itemCount } = useCart();

  return (
    <header className="sticky top-0 z-30 bg-cream-50/95 backdrop-blur border-b border-brand-200/60">
      <div className="max-w-6xl mx-auto px-4 sm:px-6 h-16 flex items-center justify-between">
        <Link href="/" className="flex items-center gap-2 group">
          <span className="w-9 h-9 rounded-full bg-brand-600 text-cream-50 flex items-center justify-center font-display font-bold text-lg group-hover:bg-brand-700 transition-colors">
            U
          </span>
          <span className="font-display font-bold text-xl text-brand-900 tracking-tight">
            Uyteck Kitchen
          </span>
        </Link>

        <nav className="hidden sm:flex items-center gap-8 text-sm font-medium text-brand-900/80">
          <Link href="/" className="hover:text-brand-600 transition-colors">
            Home
          </Link>
          <Link href="/menu" className="hover:text-brand-600 transition-colors">
            Menu
          </Link>
          <a href="#about" className="hover:text-brand-600 transition-colors">
            About
          </a>
        </nav>

        <div className="flex items-center gap-3">
          <Link
            href="/menu"
            className="hidden sm:inline-flex items-center rounded-full bg-brand-600 px-4 py-2 text-sm font-semibold text-white hover:bg-brand-700 transition-colors"
          >
            Order Online
          </Link>
          <Link
            href="/cart"
            className="relative inline-flex items-center justify-center w-10 h-10 rounded-full border border-brand-300 text-brand-700 hover:bg-brand-50 transition-colors"
            aria-label="View cart"
          >
            <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" className="w-5 h-5">
              <path
                d="M3 3h2l.4 2M7 13h10l3-8H5.4M7 13L5.4 5M7 13l-1.5 6h11.5M7 13l1 6"
                stroke="currentColor"
                strokeWidth="1.8"
                strokeLinecap="round"
                strokeLinejoin="round"
              />
              <circle cx="9" cy="21" r="1.4" fill="currentColor" />
              <circle cx="17" cy="21" r="1.4" fill="currentColor" />
            </svg>
            {itemCount > 0 && (
              <span className="absolute -top-1 -right-1 min-w-[18px] h-[18px] px-1 rounded-full bg-accent-500 text-[11px] font-bold text-brand-950 flex items-center justify-center">
                {itemCount}
              </span>
            )}
          </Link>
        </div>
      </div>
    </header>
  );
}
