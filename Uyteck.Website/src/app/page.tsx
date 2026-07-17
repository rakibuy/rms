import Link from 'next/link';
import { api } from '@/lib/api';

export default async function HomePage() {
  // Server Component: touch the branches endpoint up front purely to fail soft if the API is down —
  // the actual branch-count → picker-or-skip decision happens on /menu itself.
  try {
    await api.getBranches();
  } catch {
    // If the API is briefly unreachable, still render the marketing page — /menu itself will
    // surface a clear error when the customer actually tries to order.
  }

  return (
    <div>
      {/* ── Hero ─────────────────────────────────────────────────────────── */}
      <section className="relative overflow-hidden bg-brand-950 text-cream-50">
        <div
          className="absolute inset-0 opacity-25"
          style={{
            backgroundImage:
              'radial-gradient(circle at 20% 20%, var(--color-brand-600) 0%, transparent 45%), radial-gradient(circle at 80% 60%, var(--color-accent-500) 0%, transparent 40%)',
          }}
        />
        <div className="relative max-w-6xl mx-auto px-4 sm:px-6 py-24 sm:py-32 flex flex-col items-center text-center gap-6">
          <span className="inline-flex items-center gap-2 rounded-full bg-cream-50/10 px-4 py-1.5 text-sm font-medium text-accent-400 border border-accent-400/30">
            Now taking online orders
          </span>
          <h1 className="font-display font-extrabold text-4xl sm:text-6xl leading-tight max-w-3xl">
            Great food, made fresh, ready when you are.
          </h1>
          <p className="text-cream-100/80 text-lg max-w-xl">
            Explore our full menu, customize every dish exactly how you like it, and order online in
            under a minute. No app required.
          </p>
          <div className="flex flex-wrap items-center justify-center gap-4 mt-2">
            <Link
              href="/menu"
              className="inline-flex items-center gap-2 rounded-full bg-accent-500 px-7 py-3.5 font-semibold text-brand-950 hover:bg-accent-400 transition-colors shadow-lg shadow-accent-500/20"
            >
              Order Online
              <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" className="w-4 h-4">
                <path
                  d="M5 12h14M13 6l6 6-6 6"
                  stroke="currentColor"
                  strokeWidth="2"
                  strokeLinecap="round"
                  strokeLinejoin="round"
                />
              </svg>
            </Link>
            <Link
              href="/menu"
              className="inline-flex items-center gap-2 rounded-full border border-cream-50/30 px-7 py-3.5 font-semibold text-cream-50 hover:bg-cream-50/10 transition-colors"
            >
              View Menu
            </Link>
          </div>
        </div>
      </section>

      {/* ── Highlights ───────────────────────────────────────────────────── */}
      <section className="max-w-6xl mx-auto px-4 sm:px-6 py-16 grid sm:grid-cols-3 gap-8">
        {[
          {
            title: 'Made Fresh Daily',
            desc: 'Every dish is prepared to order using quality ingredients sourced daily.',
            icon: '🍳',
          },
          {
            title: 'Fast & Reliable',
            desc: 'Straightforward online ordering — pick your items, checkout, and track your order live.',
            icon: '⏱️',
          },
          {
            title: 'Dine-in or Takeaway',
            desc: 'Order ahead for takeaway, or scan the table QR to order right from your seat.',
            icon: '🍽️',
          },
        ].map((f) => (
          <div
            key={f.title}
            className="rounded-2xl bg-white border border-brand-100 p-6 shadow-sm hover:shadow-md transition-shadow"
          >
            <div className="text-3xl mb-3">{f.icon}</div>
            <h3 className="font-display font-bold text-lg text-brand-900 mb-1">{f.title}</h3>
            <p className="text-sm text-brand-900/70">{f.desc}</p>
          </div>
        ))}
      </section>

      {/* ── About ────────────────────────────────────────────────────────── */}
      <section id="about" className="bg-brand-50/60 border-y border-brand-100">
        <div className="max-w-6xl mx-auto px-4 sm:px-6 py-16 grid sm:grid-cols-2 gap-10 items-center">
          <div className="aspect-4/3 rounded-2xl bg-gradient-to-br from-brand-200 via-brand-300 to-accent-400 flex items-center justify-center text-7xl shadow-inner">
            🍔
          </div>
          <div>
            <h2 className="font-display font-bold text-3xl text-brand-900 mb-4">
              A menu built around what you love
            </h2>
            <p className="text-brand-900/70 leading-relaxed mb-4">
              From hearty classics to house specials, our kitchen focuses on bold flavor and quality
              ingredients. Customize every order with your choice of size, add-ons, and special
              instructions — exactly the way you want it.
            </p>
            <Link
              href="/menu"
              className="inline-flex items-center gap-2 font-semibold text-brand-600 hover:text-brand-700"
            >
              Browse the full menu
              <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" className="w-4 h-4">
                <path
                  d="M5 12h14M13 6l6 6-6 6"
                  stroke="currentColor"
                  strokeWidth="2"
                  strokeLinecap="round"
                  strokeLinejoin="round"
                />
              </svg>
            </Link>
          </div>
        </div>
      </section>

      {/* ── CTA banner ───────────────────────────────────────────────────── */}
      <section className="max-w-6xl mx-auto px-4 sm:px-6 py-16 text-center">
        <h2 className="font-display font-bold text-3xl text-brand-900 mb-3">Ready to order?</h2>
        <p className="text-brand-900/70 mb-6">It only takes a minute to build your order online.</p>
        <Link
          href="/menu"
          className="inline-flex items-center gap-2 rounded-full bg-brand-600 px-8 py-3.5 font-semibold text-white hover:bg-brand-700 transition-colors"
        >
          Start Your Order
        </Link>
      </section>
    </div>
  );
}
