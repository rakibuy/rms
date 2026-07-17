import { Routes } from '@angular/router';
import { authGuard } from '@/app/core/guards/auth.guard';

export default [
    {
        path: '',
        canActivate: [authGuard],
        loadComponent: () => import('./order-list/order-list.component').then(m => m.OrderListComponent)
    }
] as Routes;
