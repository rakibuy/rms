import { notFound } from 'next/navigation';
import { api, ApiError } from '@/lib/api';
import MenuBrowser from '@/components/MenuBrowser';

export default async function BranchMenuPage({
  params,
  searchParams,
}: {
  params: Promise<{ branchId: string }>;
  searchParams: Promise<{ table?: string }>;
}) {
  const { branchId: branchIdParam } = await params;
  const { table } = await searchParams;
  const branchId = Number(branchIdParam);

  if (!Number.isFinite(branchId) || branchId <= 0) {
    notFound();
  }

  let menu;
  try {
    menu = await api.getMenu(branchId);
  } catch (err) {
    if (err instanceof ApiError) {
      return (
        <div className="max-w-xl mx-auto px-4 py-24 text-center">
          <h1 className="font-display font-bold text-2xl text-brand-900 mb-3">Menu unavailable</h1>
          <p className="text-brand-900/70">{err.message}</p>
        </div>
      );
    }
    throw err;
  }

  const tableId = table ? Number(table) : null;

  return <MenuBrowser menu={menu} tableId={Number.isFinite(tableId) ? tableId : null} />;
}
