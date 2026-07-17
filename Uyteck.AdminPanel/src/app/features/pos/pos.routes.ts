import { Routes } from '@angular/router';
import { authGuard } from '@/app/core/guards/auth.guard';

export default [
    {
        path: '',
        canActivate: [authGuard],
        loadComponent: () => import('./pos-screen/pos-screen.component').then(m => m.PosScreenComponent)
    }
] as Routes;
