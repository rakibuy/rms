import { Routes } from '@angular/router';
import { authGuard } from '@/app/core/guards/auth.guard';

export default [
    {
        path: '',
        canActivate: [authGuard],
        loadComponent: () => import('./table-list/table-list.component').then(m => m.TableListComponent)
    }
] as Routes;
