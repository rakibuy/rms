import { Routes } from '@angular/router';
import { authGuard } from '@/app/core/guards/auth.guard';

export default [
    {
        path: '',
        canActivate: [authGuard],
        loadComponent: () => import('./shift-list/shift-list.component').then(m => m.ShiftListComponent)
    }
] as Routes;
