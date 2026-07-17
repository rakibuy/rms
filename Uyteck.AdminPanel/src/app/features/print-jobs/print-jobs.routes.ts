import { Routes } from '@angular/router';
import { authGuard } from '@/app/core/guards/auth.guard';

export default [
    {
        path: '',
        canActivate: [authGuard],
        loadComponent: () => import('./print-job-list/print-job-list.component').then(m => m.PrintJobListComponent)
    }
] as Routes;
