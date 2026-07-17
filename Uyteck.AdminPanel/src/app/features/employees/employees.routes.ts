import { Routes } from '@angular/router';
import { authGuard } from '@/app/core/guards/auth.guard';

export default [
    {
        path: '',
        canActivate: [authGuard],
        loadComponent: () => import('./employee-list/employee-list.component').then(m => m.EmployeeListComponent)
    }
] as Routes;
