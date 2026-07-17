// ============================================================
// administration.routes.ts
// Lazy-loaded routes for the Administration feature section.
// ============================================================
import { Routes } from '@angular/router';

export default [
    {
        path: 'audit-log',
        loadComponent: () =>
            import('./audit-log/audit-log.component').then(m => m.AuditLogComponent)
    },
    {
        path: 'settings',
        loadComponent: () =>
            import('./app-settings/app-settings.component').then(m => m.AppSettingsComponent)
    },
    {
        path: 'role-assignment',
        loadComponent: () =>
            // Reuse the existing UserRolesComponent — same UI, new URL
            import('../../features/users/user-roles/user-roles.component').then(m => m.UserRolesComponent)
    },
    {
        path: '',
        redirectTo: 'settings',
        pathMatch: 'full'
    }
] as Routes;
