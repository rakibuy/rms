import { Routes } from '@angular/router';
import { authGuard } from '@/app/core/guards/auth.guard';

export default [
    {
        path: '',
        canActivate: [authGuard],
        loadComponent: () => import('./supplier-list/supplier-list.component').then(m => m.SupplierListComponent)
    }
] as Routes;
