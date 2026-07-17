import Image from 'next/image';
import type { PublicMenuItem } from '@/types/api';
import { resolveImageUrl } from '@/lib/api';

export default function MenuItemCard({ item, onSelect }: { item: PublicMenuItem; onSelect: () => void }) {
  const imageUrl = resolveImageUrl(item.imageUrl);

  return (
    <button
      onClick={onSelect}
      className="text-left rounded-2xl border border-brand-100 bg-white overflow-hidden hover:border-brand-400 hover:shadow-md transition-all flex gap-3 p-3"
    >
      <div className="w-24 h-24 rounded-xl bg-brand-50 flex items-center justify-center overflow-hidden shrink-0 relative">
        {imageUrl ? (
          <Image src={imageUrl} alt={item.name} fill sizes="96px" className="object-cover" unoptimized />
        ) : (
          <span className="text-3xl">🍽️</span>
        )}
      </div>
      <div className="flex-1 min-w-0 flex flex-col justify-between py-0.5">
        <div>
          <h3 className="font-semibold text-brand-900 truncate">{item.name}</h3>
          {item.description && <p className="text-xs text-brand-900/60 line-clamp-2 mt-0.5">{item.description}</p>}
        </div>
        <div className="flex items-center justify-between mt-2">
          <span className="font-bold text-brand-600">{item.price.toFixed(2)}</span>
          <span className="w-7 h-7 rounded-full bg-brand-100 text-brand-700 flex items-center justify-center text-lg leading-none">
            +
          </span>
        </div>
      </div>
    </button>
  );
}
