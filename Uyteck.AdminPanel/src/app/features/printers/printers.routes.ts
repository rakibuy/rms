import { Routes } from '@angular/router';
import { authGuard } from '@/app/core/guards/auth.guard';

export default [
    {
        path: '',
        canActivate: [authGuard],
        loadComponent: () => import('./printer-list/printer-list.component').then(m => m.PrinterListComponent)
    }
] as Routes;
