import Link from 'next/link';

export default function SiteFooter() {
  return (
    <footer className="bg-brand-950 text-cream-100 mt-auto">
      <div className="max-w-6xl mx-auto px-4 sm:px-6 py-10 grid gap-8 sm:grid-cols-3">
        <div>
          <div className="flex items-center gap-2 mb-3">
            <span className="w-8 h-8 rounded-full bg-brand-600 flex items-center justify-center font-display font-bold">
              U
            </span>
            <span className="font-display font-bold text-lg">Uyteck Kitchen</span>
          </div>
          <p className="text-sm text-cream-200/80 max-w-xs">
            Fresh, made-to-order food served with care. Order online for takeaway or dine in with us.
          </p>
        </div>

        <div>
          <h3 className="font-semibold text-sm uppercase tracking-wide text-cream-200/70 mb-3">Explore</h3>
          <ul className="space-y-2 text-sm">
            <li>
              <Link href="/" className="hover:text-accent-400 transition-colors">
                Home
              </Link>
            </li>
            <li>
              <Link href="/menu" className="hover:text-accent-400 transition-colors">
                Menu
              </Link>
            </li>
            <li>
              <Link href="/cart" className="hover:text-accent-400 transition-colors">
                Your Cart
              </Link>
            </li>
          </ul>
        </div>

        <div>
          <h3 className="font-semibold text-sm uppercase tracking-wide text-cream-200/70 mb-3">Visit Us</h3>
          <p className="text-sm text-cream-200/80">Open daily · Dine-in &amp; Takeaway available</p>
        </div>
      </div>
      <div className="border-t border-cream-100/10 py-4 text-center text-xs text-cream-200/60">
        © {new Date().getFullYear()} Uyteck Kitchen. All rights reserved.
      </div>
    </footer>
  );
}
