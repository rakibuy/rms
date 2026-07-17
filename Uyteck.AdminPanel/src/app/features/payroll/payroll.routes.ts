import { Routes } from '@angular/router';
import { authGuard } from '@/app/core/guards/auth.guard';

export default [
    {
        path: '',
        canActivate: [authGuard],
        loadComponent: () => import('./payroll-list/payroll-list.component').then(m => m.PayrollListComponent)
    }
] as Routes;
