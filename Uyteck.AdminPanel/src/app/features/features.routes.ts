// ============================================================
// features.routes.ts – All feature routes (lazy loaded)
// Step 14: permissionGuard added per route
// ============================================================
import { Routes } from '@angular/router';
import { authGuard } from '@/app/core/guards/auth.guard';
import { permissionGuard } from '@/app/core/guards/permission.guard';

export default [
    {
        path: 'users',
        canActivate: [authGuard, permissionGuard('/users', 'READ')],
        loadChildren: () => import('./users/users.routes')
    },
    {
        path: 'roles',
        canActivate: [authGuard, permissionGuard('/roles', 'READ')],
        loadChildren: () => import('./roles/roles.routes')
    },
    {
        path: 'menus',
        canActivate: [authGuard, permissionGuard('/menus', 'READ')],
        loadChildren: () => import('./menus/menus.routes')
    },
    {
        path: 'permissions',
        canActivate: [authGuard, permissionGuard('/permissions', 'READ')],
        loadChildren: () => import('./role-permissions/role-permissions.routes')
    },
    {
        path: 'ai',
        canActivate: [authGuard],
        loadChildren: () => import('./ai-assistant/ai-assistant.routes')
    },
    {
        path: 'administration',
        canActivate: [authGuard],
        loadChildren: () => import('./administration/administration.routes')
    },
    {
        path: 'profile',
        canActivate: [authGuard],
        loadChildren: () => import('./profile/profile.routes')
    },
    {
        path: 'whatsapp',
        canActivate: [authGuard],
        loadChildren: () => import('./whatsapp/whatsapp.routes')
    },
    {
        path: 'file-manager',
        canActivate: [authGuard],
        loadChildren: () => import('./file-manager/file-manager.routes')
    },
    {
        path: 'email-templates',
        canActivate: [authGuard],
        loadChildren: () => import('./email-templates/email-templates.routes')
    },
    {
        path: 'sms',
        canActivate: [authGuard],
        loadChildren: () => import('./sms/sms.routes')
    },
    {
        path: 'branches',
        canActivate: [authGuard, permissionGuard('/branches', 'READ')],
        loadChildren: () => import('./branches/branches.routes')
    },
    {
        path: 'restaurant-profile',
        canActivate: [authGuard],
        loadChildren: () => import('./restaurant-profile/restaurant-profile.routes')
    },
    {
        path: 'menu-categories',
        canActivate: [authGuard, permissionGuard('/menu-categories', 'READ')],
        loadChildren: () => import('./menu-categories/menu-categories.routes')
    },
    {
        path: 'menu-items',
        canActivate: [authGuard, permissionGuard('/menu-items', 'READ')],
        loadChildren: () => import('./menu-items/menu-items.routes')
    },
    {
        path: 'addons',
        canActivate: [authGuard, permissionGuard('/addons', 'READ')],
        loadChildren: () => import('./addons/addons.routes')
    },
    {
        path: 'tables',
        canActivate: [authGuard, permissionGuard('/tables', 'READ')],
        loadChildren: () => import('./tables/tables.routes')
    },
    {
        path: 'reservations',
        canActivate: [authGuard, permissionGuard('/reservations', 'READ')],
        loadChildren: () => import('./reservations/reservations.routes')
    },
    {
        path: 'pos',
        canActivate: [authGuard, permissionGuard('/pos', 'READ')],
        loadChildren: () => import('./pos/pos.routes')
    },
    {
        path: 'kds',
        canActivate: [authGuard, permissionGuard('/kds', 'READ')],
        loadChildren: () => import('./kds/kds.routes')
    },
    {
        path: 'orders',
        canActivate: [authGuard, permissionGuard('/orders', 'READ')],
        loadChildren: () => import('./orders/orders.routes')
    },
    {
        path: 'customers',
        canActivate: [authGuard, permissionGuard('/customers', 'READ')],
        loadChildren: () => import('./customers/customers.routes')
    },
    {
        path: 'membership-levels',
        canActivate: [authGuard, permissionGuard('/membership-levels', 'READ')],
        loadChildren: () => import('./membership-levels/membership-levels.routes')
    },
    {
        path: 'coupons',
        canActivate: [authGuard, permissionGuard('/coupons', 'READ')],
        loadChildren: () => import('./coupons/coupons.routes')
    },
    {
        path: 'raw-materials',
        canActivate: [authGuard, permissionGuard('/raw-materials', 'READ')],
        loadChildren: () => import('./raw-materials/raw-materials.routes')
    },
    {
        path: 'suppliers',
        canActivate: [authGuard, permissionGuard('/suppliers', 'READ')],
        loadChildren: () => import('./suppliers/suppliers.routes')
    },
    {
        path: 'purchase-orders',
        canActivate: [authGuard, permissionGuard('/purchase-orders', 'READ')],
        loadChildren: () => import('./purchase-orders/purchase-orders.routes')
    },
    {
        path: 'recipes',
        canActivate: [authGuard, permissionGuard('/recipes', 'READ')],
        loadChildren: () => import('./recipes/recipes.routes')
    },
    {
        path: 'delivery-staff',
        canActivate: [authGuard, permissionGuard('/delivery-staff', 'READ')],
        loadChildren: () => import('./delivery-staff/delivery-staff.routes')
    },
    {
        path: 'deliveries',
        canActivate: [authGuard, permissionGuard('/deliveries', 'READ')],
        loadChildren: () => import('./deliveries/deliveries.routes')
    },
    {
        path: 'employees',
        canActivate: [authGuard, permissionGuard('/employees', 'READ')],
        loadChildren: () => import('./employees/employees.routes')
    },
    {
        path: 'shifts',
        canActivate: [authGuard, permissionGuard('/shifts', 'READ')],
        loadChildren: () => import('./shifts/shifts.routes')
    },
    {
        path: 'attendance',
        canActivate: [authGuard, permissionGuard('/attendance', 'READ')],
        loadChildren: () => import('./attendance/attendance.routes')
    },
    {
        path: 'leave-requests',
        canActivate: [authGuard, permissionGuard('/leave-requests', 'READ')],
        loadChildren: () => import('./leave-requests/leave-requests.routes')
    },
    {
        path: 'payroll',
        canActivate: [authGuard, permissionGuard('/payroll', 'READ')],
        loadChildren: () => import('./payroll/payroll.routes')
    },
    {
        path: 'expense-categories',
        canActivate: [authGuard, permissionGuard('/expense-categories', 'READ')],
        loadChildren: () => import('./expense-categories/expense-categories.routes')
    },
    {
        path: 'expenses',
        canActivate: [authGuard, permissionGuard('/expenses', 'READ')],
        loadChildren: () => import('./expenses/expenses.routes')
    },
    {
        path: 'tax-rules',
        canActivate: [authGuard, permissionGuard('/tax-rules', 'READ')],
        loadChildren: () => import('./tax-rules/tax-rules.routes')
    },
    {
        path: 'accounting-reports',
        canActivate: [authGuard, permissionGuard('/accounting-reports', 'READ')],
        loadChildren: () => import('./accounting-reports/accounting-reports.routes')
    },
    {
        path: 'journal-entries',
        canActivate: [authGuard, permissionGuard('/journal-entries', 'READ')],
        loadChildren: () => import('./journal-entries/journal-entries.routes')
    },
    {
        path: 'reports',
        canActivate: [authGuard],
        loadChildren: () => import('./reports/reports.routes')
    },
    {
        path: 'stock-transfers',
        canActivate: [authGuard, permissionGuard('/stock-transfers', 'READ')],
        loadChildren: () => import('./stock-transfers/stock-transfers.routes')
    },
    {
        path: 'printers',
        canActivate: [authGuard, permissionGuard('/printers', 'READ')],
        loadChildren: () => import('./printers/printers.routes')
    },
    {
        path: 'print-jobs',
        canActivate: [authGuard, permissionGuard('/print-jobs', 'READ')],
        loadChildren: () => import('./print-jobs/print-jobs.routes')
    },
    {
        path: 'ip-restrictions',
        canActivate: [authGuard, permissionGuard('/ip-restrictions', 'READ')],
        loadChildren: () => import('./ip-restrictions/ip-restrictions.routes')
    },
    {
        path: 'system-backup',
        canActivate: [authGuard, permissionGuard('/system-backup', 'READ')],
        loadChildren: () => import('./system-backup/system-backup.routes')
    }
] as Routes;
