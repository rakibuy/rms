import { Routes } from '@angular/router';
import { authGuard } from '@/app/core/guards/auth.guard';

export default [
    {
        path: '',
        canActivate: [authGuard],
        loadComponent: () => import('./membership-level-list/membership-level-list.component').then(m => m.MembershipLevelListComponent)
    }
] as Routes;
