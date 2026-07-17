import { Routes } from '@angular/router';
import { authGuard } from '@/app/core/guards/auth.guard';

export default [
    {
        path: '',
        canActivate: [authGuard],
        loadComponent: () => import('./expense-category-list/expense-category-list.component').then(m => m.ExpenseCategoryListComponent)
    }
] as Routes;
