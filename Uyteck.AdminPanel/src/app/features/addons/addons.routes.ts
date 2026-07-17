import { Routes } from '@angular/router';
import { authGuard } from '@/app/core/guards/auth.guard';

export default [
    {
        path: '',
        canActivate: [authGuard],
        loadComponent: () => import('./addon-list/addon-list.component').then(m => m.AddonListComponent)
    }
] as Routes;
