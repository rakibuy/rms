import { Routes } from '@angular/router';
import { authGuard } from '@/app/core/guards/auth.guard';

export default [
    {
        path: '',
        canActivate: [authGuard],
        loadComponent: () => import('./ip-restriction-list/ip-restriction-list.component').then(m => m.IpRestrictionListComponent)
    }
] as Routes;
