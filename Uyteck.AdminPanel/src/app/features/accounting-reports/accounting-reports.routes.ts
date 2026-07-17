import { Routes } from '@angular/router';
import { authGuard } from '@/app/core/guards/auth.guard';

export default [
    {
        path: '',
        canActivate: [authGuard],
        loadComponent: () => import('./accounting-reports.component').then(m => m.AccountingReportsComponent)
    }
] as Routes;
