import { Routes } from '@angular/router';
import { authGuard } from '@/app/core/guards/auth.guard';

export default [
    {
        path: '',
        canActivate: [authGuard],
        loadComponent: () => import('./menu-list/menu-list.component').then(m => m.MenuListComponent)
    },
    {
        path: 'categories',
        canActivate: [authGuard],
        loadComponent: () => import('./menu-categories/menu-category-list.component').then(m => m.MenuCategoryListComponent)
    }
] as Routes;
