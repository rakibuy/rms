import type {
  ApiResponse,
  PlacePublicOrderRequest,
  PublicBranch,
  PublicMenu,
  PublicOrderConfirmation,
  PublicOrderStatus,
  PublicTableInfo,
} from '@/types/api';

/**
 * Base URL for the Uyteck.WebAPI backend. Never hardcode this elsewhere — always go through this
 * module (mirrors the `environment.apiBaseUrl` convention used by Uyteck.AdminPanel).
 */
export const API_BASE_URL = process.env.NEXT_PUBLIC_API_BASE_URL ?? 'https://localhost:5001';

/**
 * The backend's dev HTTPS certificate is a local ASP.NET Core dev-cert (self-signed). Browsers on
 * this machine already trust it (via `dotnet dev-certs https --trust`), but Node's `fetch` does not
 * consult the Windows certificate store the same way, so server-side requests (Server Components,
 * Route Handlers) fail with `DEPTH_ZERO_SELF_SIGNED_CERT` unless TLS verification is relaxed.
 *
 * We do NOT swallow this per-request or add a blanket `rejectUnauthorized: false` agent here — that
 * would silently paper over real TLS errors in production. Instead, `npm run dev` sets
 * `NODE_TLS_REJECT_UNAUTHORIZED=0` for the whole dev process (see package.json), which is the
 * standard, explicit way to handle a known local-dev-only self-signed cert. `next build`/`next start`
 * do NOT set that flag, so a production deployment behind a real cert is unaffected and any genuine
 * TLS problem there will still fail loudly.
 */

class ApiError extends Error {
  constructor(
    message: string,
    public readonly errors: string[] = [],
  ) {
    super(message);
    this.name = 'ApiError';
  }
}

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  let res: Response;
  try {
    res = await fetch(`${API_BASE_URL}${path}`, {
      ...init,
      headers: {
        'Content-Type': 'application/json',
        ...(init?.headers ?? {}),
      },
      cache: 'no-store',
    });
  } catch (err) {
    throw new ApiError(
      `Could not reach the server at ${API_BASE_URL}. Is the API running? (${(err as Error).message})`,
    );
  }

  let body: ApiResponse<T> | undefined;
  try {
    body = (await res.json()) as ApiResponse<T>;
  } catch {
    // Non-JSON response (e.g. a raw 500 HTML page) — fall through to the status-based error below.
  }

  if (!res.ok || !body?.success) {
    const message = body?.message || `Request failed with status ${res.status}`;
    throw new ApiError(message, body?.errors ?? []);
  }

  return body.data;
}

/** Prefixes a relative file-storage URL (e.g. `/uploads/menu-items/x.jpg`) with the API's base URL,
 * mirroring the exact logic Uyteck.AdminPanel uses in menu-item-form.component.ts (`resolveImageUrl`).
 * Absolute URLs (already starting with http) are returned unchanged. */
export function resolveImageUrl(url: string | null | undefined): string | null {
  if (!url) return null;
  return url.startsWith('http') ? url : `${API_BASE_URL}${url}`;
}

export const api = {
  getBranches: () => request<PublicBranch[]>('/api/public/branches'),

  getMenu: (branchId: number) => request<PublicMenu>(`/api/public/menu/${branchId}`),

  getTableInfo: (tableId: number) => request<PublicTableInfo>(`/api/public/menu/table/${tableId}`),

  placeOrder: (dto: PlacePublicOrderRequest) =>
    request<PublicOrderConfirmation>('/api/public/orders', {
      method: 'POST',
      body: JSON.stringify(dto),
    }),

  getOrderStatus: (id: number) => request<PublicOrderStatus>(`/api/public/orders/${id}/status`),
};

export { ApiError };
