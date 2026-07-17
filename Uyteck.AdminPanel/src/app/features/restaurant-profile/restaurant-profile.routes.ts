import { Routes } from '@angular/router';
import { authGuard } from '@/app/core/guards/auth.guard';

export default [
    {
        path: '',
        canActivate: [authGuard],
        loadComponent: () => import('./restaurant-profile.component').then(m => m.RestaurantProfileComponent)
    }
] as Routes;
