import { Routes } from '@angular/router';
import { authGuard } from '@/app/core/guards/auth.guard';

export default [
    {
        path: '',
        canActivate: [authGuard],
        loadComponent: () => import('./leave-request-list/leave-request-list.component').then(m => m.LeaveRequestListComponent)
    }
] as Routes;
