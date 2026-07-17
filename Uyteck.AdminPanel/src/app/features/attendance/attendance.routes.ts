import { Routes } from '@angular/router';
import { authGuard } from '@/app/core/guards/auth.guard';

export default [
    {
        path: '',
        canActivate: [authGuard],
        loadComponent: () => import('./attendance-list/attendance-list.component').then(m => m.AttendanceListComponent)
    }
] as Routes;
