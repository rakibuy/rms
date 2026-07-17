'use client';

import { useRouter } from 'next/navigation';
import type { PublicBranch } from '@/types/api';

export default function BranchPicker({ branches }: { branches: PublicBranch[] }) {
  const router = useRouter();

  return (
    <div className="grid sm:grid-cols-2 gap-4">
      {branches.map((branch) => (
        <button
          key={branch.id}
          onClick={() => router.push(`/menu/${branch.id}`)}
          className="text-left rounded-2xl border border-brand-200 bg-white p-6 hover:border-brand-500 hover:shadow-md transition-all"
        >
          <div className="flex items-start gap-3">
            <span className="w-10 h-10 rounded-full bg-brand-100 text-brand-700 flex items-center justify-center shrink-0">
              <svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 24 24" fill="none" className="w-5 h-5">
                <path
                  d="M12 21s7-6.5 7-11.5A7 7 0 0 0 5 9.5C5 14.5 12 21 12 21Z"
                  stroke="currentColor"
                  strokeWidth="1.8"
                />
                <circle cx="12" cy="9.5" r="2.3" stroke="currentColor" strokeWidth="1.8" />
              </svg>
            </span>
            <div>
              <h2 className="font-display font-bold text-lg text-brand-900">{branch.name}</h2>
              {branch.address && <p className="text-sm text-brand-900/70 mt-0.5">{branch.address}</p>}
              {branch.phone && <p className="text-sm text-brand-900/50 mt-0.5">{branch.phone}</p>}
            </div>
          </div>
        </button>
      ))}
    </div>
  );
}
