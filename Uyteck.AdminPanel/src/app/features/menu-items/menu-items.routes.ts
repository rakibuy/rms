import { Routes } from '@angular/router';
import { authGuard } from '@/app/core/guards/auth.guard';

export default [
    {
        path: '',
        canActivate: [authGuard],
        loadComponent: () => import('./menu-item-list/menu-item-list.component').then(m => m.MenuItemListComponent)
    }
] as Routes;
