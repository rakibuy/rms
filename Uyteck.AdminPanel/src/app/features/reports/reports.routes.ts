import { Routes } from '@angular/router';
import { authGuard } from '@/app/core/guards/auth.guard';
import { permissionGuard } from '@/app/core/guards/permission.guard';

const loadReports = () => import('./reports.component').then(m => m.ReportsComponent);

export default [
    { path: 'sales',     canActivate: [authGuard, permissionGuard('/reports/sales', 'READ')],     loadComponent: loadReports, data: { tab: 'sales' } },
    { path: 'inventory', canActivate: [authGuard, permissionGuard('/reports/inventory', 'READ')], loadComponent: loadReports, data: { tab: 'inventory' } },
    { path: 'customers', canActivate: [authGuard, permissionGuard('/reports/customers', 'READ')], loadComponent: loadReports, data: { tab: 'customers' } },
    { path: 'employees', canActivate: [authGuard, permissionGuard('/reports/employees', 'READ')], loadComponent: loadReports, data: { tab: 'employees' } },
    { path: 'tax',        canActivate: [authGuard, permissionGuard('/reports/tax', 'READ')],        loadComponent: loadReports, data: { tab: 'tax' } },
    { path: 'purchases', canActivate: [authGuard, permissionGuard('/reports/purchases', 'READ')], loadComponent: loadReports, data: { tab: 'purchases' } },
    { path: 'kitchen',   canActivate: [authGuard, permissionGuard('/reports/kitchen', 'READ')],   loadComponent: loadReports, data: { tab: 'kitchen' } },
    { path: 'delivery',  canActivate: [authGuard, permissionGuard('/reports/delivery', 'READ')],  loadComponent: loadReports, data: { tab: 'delivery' } },
    { path: '', redirectTo: 'sales', pathMatch: 'full' }
] as Routes;
