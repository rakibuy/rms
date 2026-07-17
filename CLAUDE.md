# CLAUDE.md — Uyteck Platform

This repo is a full-stack admin platform. Two projects talk over HTTP + SignalR:

| Project | Path | Stack | URL |
|---|---|---|---|
| Admin Panel (frontend) | `Uyteck.AdminPanel/` | Angular 21 (standalone + signals), PrimeNG 21 (Sakai), Tailwind 4 | `http://localhost:4200` |
| Web API (backend) | `Uyteck.WebAPI/` | .NET 10, Clean Architecture, EF Core + PostgreSQL, JWT, SignalR, Hangfire, Serilog | `https://localhost:5001` |

> **For full architecture + the end-to-end "add a feature" recipe, read the `uyteck-platform` skill. For frontend UI work (tables, theme colors, folder structure), the `uyteck-ui` skill is MANDATORY.** (`.claude/skills/`). This file is the always-loaded quick reference; the skills have the detail. **Keep the platform skill's Feature Registry updated when you add features.**

## Frontend UI rules — ALWAYS apply (details in `uyteck-ui` skill)

The user expects these applied automatically, without being asked:
1. **Tables:** every list/table view uses the shared `<uyteck-table>` (`shared/components/uyteck-table`) with `menuUrl` for permission-aware buttons — never a raw `<p-table>`.
2. **Colors:** use theme tokens only — Tailwind `text-primary` / `text-surface-*` / `text-muted-color` / `bg-surface-*` in templates, `var(--primary-color)` / `var(--surface-*)` in SCSS. **Never** hardcode hex/rgb/`gray-*` — everything must follow the active theme.
3. **Structure:** new features are vertical slices under `features/<feature>/` (models/services/list/form) mirroring `users/`; standalone components, `signal()`/`inject()`, API paths in `core/constants/api-endpoints.ts`, reuse `shared/` + `core/services`.

## Non-negotiable rules

- **Features are vertical slices** — a new capability means changes in BOTH projects. Copy the **Users** feature as the template; never invent a new shape.
- **Backend responses** are always wrapped in `ApiResponse<T>` (lists → `PagedResult<T>`). Controllers are thin: inject services + `ILogger`, `try/catch`, return `ApiResponse`. Business logic lives in `Uyteck.Application/Services`, not controllers.
- **RBAC** is enforced by attributes in `Uyteck.WebAPI/Attributes/RequirePermissionAttribute.cs` — e.g. `[RequirePermission(PermissionType.READ)]`. Permission enum: `Uyteck.Core/enum/DBEnumcs.cs`.
- **DI is manual** — register every new repository/service in `Uyteck.WebAPI/Program.cs` (match lifetime: DB-touching = `Scoped`, hub/cache = `Singleton`).
- **Frontend never hardcodes URLs** — add the path to `Uyteck.AdminPanel/src/app/core/constants/api-endpoints.ts` first, then call it via `` `${environment.apiBaseUrl}${API.<AREA>.<ENDPOINT>}` ``.
- **Frontend is standalone + signals + `inject()`** — no NgModules, no constructor DI. Reuse `shared/components/uyteck-table` and `confirm-dialog`. Register features in `features/features.routes.ts` guarded by `authGuard` + `permissionGuard('/<url>', 'READ')`.
- **TS path alias:** `@/*` → `src/*`.

## Build / run

```bash
# Backend (from Uyteck.WebAPI/)
dotnet run --project Uyteck.WebAPI            # https://localhost:5001, Swagger at /swagger (dev)
dotnet ef migrations add <Name> --project Uyteck.Infrastructure --startup-project Uyteck.WebAPI
dotnet ef database update       --project Uyteck.Infrastructure --startup-project Uyteck.WebAPI

# Frontend (from Uyteck.AdminPanel/)
npm install && npm start                      # http://localhost:4200
npm run build                                 # → dist/
```

## Key facts

- Default login: **admin / Admin@123** (seeded SuperAdmin). DB: PostgreSQL, database `UyteckRmsDb` (`Uyteck.WebAPI/appsettings.json`).
- Migrations auto-apply on startup; `DatabaseSeeder` seeds menus, SuperAdmin role + all permissions, and the admin user.
- Auth: JWT bearer + refresh token; flat permission claims in the JWT, menu-scoped permissions in the login response body / localStorage.
- Real-time via SignalR at `/notification-hub`. Background jobs via Hangfire (`/hangfire`). Health at `/health`.
