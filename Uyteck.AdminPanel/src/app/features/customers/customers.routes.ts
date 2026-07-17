import { Routes } from '@angular/router';
import { authGuard } from '@/app/core/guards/auth.guard';

export default [
    {
        path: '',
        canActivate: [authGuard],
        loadComponent: () => import('./customer-list/customer-list.component').then(m => m.CustomerListComponent)
    }
] as Routes;
