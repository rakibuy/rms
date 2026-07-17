import { Routes } from '@angular/router';
import { authGuard } from '@/app/core/guards/auth.guard';

export default [
    {
        path: '',
        canActivate: [authGuard],
        loadComponent: () => import('./delivery-list/delivery-list.component').then(m => m.DeliveryListComponent)
    }
] as Routes;
