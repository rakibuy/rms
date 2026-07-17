import { Routes } from '@angular/router';
import { authGuard } from '@/app/core/guards/auth.guard';

export default [
    {
        path: '',
        canActivate: [authGuard],
        loadComponent: () => import('./user-list/user-list.component').then(m => m.UserListComponent)
    },
    {
        // Legacy URL — redirect to new location under Administration
        path: 'roles',
        redirectTo: '/administration/role-assignment',
        pathMatch: 'full'
    }
] as Routes;
