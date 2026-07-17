import { Routes } from '@angular/router';
import { authGuard } from '@/app/core/guards/auth.guard';

export default [
    {
        path: '',
        canActivate: [authGuard],
        loadComponent: () => import('./raw-material-list/raw-material-list.component').then(m => m.RawMaterialListComponent)
    }
] as Routes;
