import { Routes } from '@angular/router';
import { authGuard } from '@/app/core/guards/auth.guard';

export default [
    {
        path: '',
        canActivate: [authGuard],
        loadComponent: () => import('./branch-list/branch-list.component').then(m => m.BranchListComponent)
    }
] as Routes;
