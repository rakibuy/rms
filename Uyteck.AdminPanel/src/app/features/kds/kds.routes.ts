import { Routes } from '@angular/router';
import { authGuard } from '@/app/core/guards/auth.guard';

export default [
    {
        path: '',
        canActivate: [authGuard],
        loadComponent: () => import('./kds-screen/kds-screen.component').then(m => m.KdsScreenComponent)
    }
] as Routes;
