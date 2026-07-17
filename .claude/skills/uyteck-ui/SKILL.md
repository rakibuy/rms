---
name: uyteck-ui
description: >
  MANDATORY frontend conventions for the Uyteck.AdminPanel (Angular 21 + PrimeNG) project.
  Read and APPLY this automatically before writing or changing ANY Angular UI here —
  components, pages, lists/tables, forms, styling, or feature folders. It enforces the three
  house rules the user always wants without being asked: (1) use the shared <uyteck-table>
  for every list/table view, (2) use theme color tokens only — never hardcoded colors — so
  everything follows the active theme, (3) follow the feature folder structure and standalone
  + signals + inject patterns. Trigger on any .ts/.html/.scss work under Uyteck.AdminPanel/src.
---

# Uyteck Admin Panel — UI Conventions (apply automatically)

When doing ANY frontend work in `Uyteck.AdminPanel/`, follow these three rules by default. The user should never have to restate them.

---

## Rule 1 — Always use the shared `<uyteck-table>` for lists/tables

Never build a raw `<p-table>` or hand-rolled table for a list view. Use the shared component at
`src/app/shared/components/uyteck-table/uyteck-table.ts` with models from
`src/app/shared/models/table.models.ts`.

**Component API:**
- Inputs: `[columns]` (`UyteckColumn[]`), `[data]` (`any[]`), `[loading]` (`boolean`), `[config]` (`UyteckTableConfig`), `menuUrl` (string — enables permission-based Add/Edit/Delete button visibility via `AuthService.hasPermission`), `[(selectedRows)]`.
- Outputs: `(onAddClick)`, `(onRowEdit)`, `(onRowDelete)`, `(onLazyLoad)` (server-side paging/sort), `(onRowSelect)`, `(onRowUnselect)`.
- Column types: `'text' | 'number' | 'date' | 'currency' | 'badge' | 'boolean' | 'actions'`. Use `formatter`, `badgeSeverity`, `dateFormat`, `align`, `width`, `hideOnMobile` on columns as needed.

**Canonical usage (mirror the Roles/Users feature):**
```ts
import { UyteckTable } from '@/app/shared/components/uyteck-table/uyteck-table';
import { UyteckColumn, UyteckTableConfig } from '@/app/shared/models/table.models';
// template:
//   <uyteck-table [columns]="columns" [data]="rows()" [config]="tableConfig"
//     [loading]="loading()" menuUrl="/products"
//     (onAddClick)="openForm(null)" (onRowEdit)="openForm($event)" (onRowDelete)="confirmDelete($event)" />

readonly columns: UyteckColumn[] = [
  { field: 'name',   header: 'Name',   sortable: true,  minWidth: '160px' },
  { field: 'price',  header: 'Price',  sortable: true,  type: 'currency', currencyCode: 'BDT', align: 'right' },
  { field: 'active', header: 'Status', type: 'badge', badgeSeverity: v => v ? 'success' : 'danger' },
];
readonly tableConfig: UyteckTableConfig = {
  title: 'Products', globalFilter: true, globalFilterFields: ['name'],
  addButton: true, addButtonLabel: 'Add Product', striped: true, rows: 10,
};
```
- Always pass `menuUrl="/<feature-url>"` so CREATE/UPDATE/DELETE buttons respect the user's permissions.
- For destructive actions use the shared `<app-confirm-dialog>` + `ConfirmationService`; for feedback use `ToastService` (`@/app/core/services/toast.service`). Do not use `window.confirm`/`alert`.
- Edit/Add forms open in a `p-dialog` hosting a separate `*-form` component (see `roles/role-list` + `roles/role-form`).

## Rule 2 — Theme colors only (never hardcode)

Everything must follow the active theme (the topbar palette 🎨 changes `--p-primary-*` at runtime). **Never** write hardcoded hex/rgb/named colors in components or SCSS for themable surfaces, text, borders, or brand accents.

**In component templates/HTML — use Tailwind theme classes:**
| Need | Use | Not |
|---|---|---|
| Brand / accent text | `text-primary` | `style="color:#10b981"` |
| Primary heading text | `text-surface-900 dark:text-surface-0` | `text-black` |
| Secondary / body text | `text-surface-600 dark:text-surface-300` | `text-gray-500` |
| Muted / hint text | `text-muted-color` | `text-gray-400` |
| Card / panel background | `bg-surface-0 dark:bg-surface-900` | `bg-white` |
| Page background | `bg-surface-50 dark:bg-surface-950` | `bg-gray-100` |

**In SCSS — use the CSS variables** (the ones already used across `assets/layout/`):
`var(--primary-color)`, `var(--primary-contrast-color)`, `var(--text-color)`, `var(--text-color-secondary)`, `var(--surface-card)`, `var(--surface-border)`, `var(--surface-hover)`, `var(--surface-ground)`, `var(--content-border-radius)`, `var(--transition-duration)`.

Because of this, brand text (e.g. the login wordmark, the "Sign In" primary button) automatically recolors when the theme changes — verified: setting `--p-primary-color` recolors every `text-primary` element. Keep it that way.

## Rule 3 — Follow the feature folder structure & component patterns

New feature = a vertical slice under `src/app/features/<feature>/`, mirroring `users/`:
```
features/<feature>/
  <feature>.routes.ts          # lazy child routes (default export Routes[])
  models/<feature>.models.ts   # interfaces mirroring backend DTOs (camelCase)
  services/<feature>.service.ts # @Injectable({providedIn:'root'}); inject(HttpClient);
                                #   base = environment.apiBaseUrl; URLs from API.* registry
  <feature>-list/…component.ts  # list view using <uyteck-table>
  <feature>-form/…component.ts  # add/edit form (hosted in a p-dialog by the list)
```
Then register the route in `features/features.routes.ts` guarded by `authGuard` + `permissionGuard('/<url>','READ')`, and add the endpoint block to `core/constants/api-endpoints.ts`.

**Component rules (non-negotiable):**
- `standalone: true`; state via `signal()`/`computed()`; dependencies via `inject()` (never constructor DI).
- **Never hardcode an API URL.** Add it to `core/constants/api-endpoints.ts` first, then call `` `${this.base}${API.<AREA>.<X>}` ``.
- Services return `Observable<ApiResponse<T>>`; lists use `PagedResult<T>`. Models mirror backend DTOs field-for-field.
- Path alias `@/*` → `src/*`.
- Reuse `shared/` components (`uyteck-table`, `confirm-dialog`) and `core/services` (`toast.service`, `auth.service`, `notification.service`) — don't reinvent them.

## Rule 4 — Forms (mirror `role-form` / `user-form`)

- **Reactive forms** via `inject(FormBuilder)` — not template-driven. `input()` for the entity being edited, `output()` for `saved` and `cancelled`.
- PrimeNG controls: `pInputText`, `pTextarea`, `p-select` (with `optionLabel`/`optionValue`/`[showClear]`), `p-button` (`[loading]`, `icon`).
- Validation: `isInvalid(field)` helper (`c?.invalid && (c.dirty || c.touched)`); on submit `if (this.form.invalid) { this.form.markAllAsTouched(); return; }`. Show errors as `<small class="text-red-500 text-xs">`.
- A `saving = signal(false)` drives button `[loading]`.
- Submit flow: build the DTO → call the service → `next: res => { if (res.success) this.saved.emit(); else this.toast.error(res.message); }`, `error: () => this.toast.error('Operation failed.')`. Always reset `saving`.
- The list opens the form inside a `<p-dialog [(visible)]="showForm">` wrapped in `@if (showForm) { … }`.

## Rule 5 — Data, feedback, permissions (the wiring you always repeat)

- **Every HTTP call returns `Observable<ApiResponse<T>>`** — always branch on `res.success`, use `res.data`, and surface `res.message` on failure. Standard shape:
  ```ts
  this.svc.getAll().subscribe({
    next: res => { if (res.success) this.rows.set(res.data); this.loading.set(false); },
    error: () => this.loading.set(false),
  });
  ```
- **Feedback:** `ToastService` (`success`/`error`/`warn`/`info`) — never `alert()`. **Confirm destructive actions** with `ConfirmationService` + `<app-confirm-dialog>`.
- **Permissions:** `AuthService.hasPermission(menuUrl, permission)` (permission ∈ CREATE/READ/UPDATE/DELETE/…). Route guarding is `permissionGuard('/url','READ')`; `<uyteck-table menuUrl>` hides buttons the user can't use. The current user + token live in `localStorage['enterprise_user']` and expired tokens auto-clear on load — read state via `AuthService` signals (`isLoggedIn`, `currentUser`, `token`), never parse the JWT yourself.
- **Colors of semantic state** (validation red, success green) via Tailwind `text-red-500` / severity props are fine — Rule 2 is about brand/surface/border colors, which must be theme tokens.

## Rule 6 — Theme & navigation are data-driven (don't hardcode)

- Theme is managed by `LayoutService` (config persisted in `localStorage['uyteck_layout_config']`: `preset` Aura, `primary` emerald, `surface`, `darkTheme`, `menuMode`, `fontSize`). Dark mode = `app-dark` class on `<html>`; font size = `app-fs-{small|medium|large}`. Respect these — don't add competing global styles.
- **The sidebar menu is built from the backend** (`MenuService` → `app.menu.ts`), grouped by category. To add a nav item you seed a menu row in the backend `DatabaseSeeder` (Url must match the Angular route), **not** by hardcoding it in `app.menu.ts`.

---

**Quick self-check before finishing any UI change:**
1. Is every list rendered through `<uyteck-table>` with a `menuUrl`?
2. Are all brand/surface/border colors theme tokens (no hex/rgb/`gray-*`)?
3. Feature in the right folder, standalone + `signal()`/`inject()`, API path in `api-endpoints.ts`?
4. Forms reactive (FormBuilder), submit branches on `res.success`, feedback via `ToastService`?
5. Destructive actions confirmed via `ConfirmationService` + `<app-confirm-dialog>`?
6. New nav item seeded in backend `DatabaseSeeder` (not hardcoded in `app.menu.ts`)?

If any answer is "no", fix it before done — the user expects these applied automatically. See the full-stack skill `uyteck-platform` for backend + architecture.
