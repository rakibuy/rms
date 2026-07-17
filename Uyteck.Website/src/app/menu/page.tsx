import { redirect } from 'next/navigation';
import { api, ApiError } from '@/lib/api';
import BranchPicker from '@/components/BranchPicker';

/** Server Component: if there's exactly one active branch, skip straight to its menu. If there's
 * more than one, show a location picker. If none (or the API is down), show a friendly error. */
export default async function MenuEntryPage() {
  let branches;
  try {
    branches = await api.getBranches();
  } catch (err) {
    const message = err instanceof ApiError ? err.message : 'Could not reach the restaurant server.';
    return (
      <div className="max-w-xl mx-auto px-4 py-24 text-center">
        <h1 className="font-display font-bold text-2xl text-brand-900 mb-3">We can&apos;t load the menu right now</h1>
        <p className="text-brand-900/70">{message}</p>
      </div>
    );
  }

  if (branches.length === 0) {
    return (
      <div className="max-w-xl mx-auto px-4 py-24 text-center">
        <h1 className="font-display font-bold text-2xl text-brand-900 mb-3">No locations available</h1>
        <p className="text-brand-900/70">Please check back soon.</p>
      </div>
    );
  }

  if (branches.length === 1) {
    redirect(`/menu/${branches[0].id}`);
  }

  return (
    <div className="max-w-3xl mx-auto px-4 sm:px-6 py-16">
      <h1 className="font-display font-bold text-3xl text-brand-900 mb-2 text-center">Choose your location</h1>
      <p className="text-brand-900/70 text-center mb-10">
        Select a branch to see its menu and start your order.
      </p>
      <BranchPicker branches={branches} />
    </div>
  );
}
