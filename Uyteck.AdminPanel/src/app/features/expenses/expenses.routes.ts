import { Routes } from '@angular/router';
import { authGuard } from '@/app/core/guards/auth.guard';

export default [
    {
        path: '',
        canActivate: [authGuard],
        loadComponent: () => import('./expense-list/expense-list.component').then(m => m.ExpenseListComponent)
    }
] as Routes;
