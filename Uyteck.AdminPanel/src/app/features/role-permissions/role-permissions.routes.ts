import { Routes } from '@angular/router';
import { authGuard } from '@/app/core/guards/auth.guard';

export default [
    {
        path: '',
        canActivate: [authGuard],
        loadComponent: () =>
            import('./permission-grid/permission-grid.component').then(m => m.PermissionGridComponent)
    }
] as Routes;
