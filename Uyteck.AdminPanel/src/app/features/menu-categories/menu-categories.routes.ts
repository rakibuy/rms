import { Routes } from '@angular/router';
import { authGuard } from '@/app/core/guards/auth.guard';

export default [
    {
        path: '',
        canActivate: [authGuard],
        loadComponent: () => import('./menu-category-list/menu-category-list.component').then(m => m.MenuCategoryListComponent)
    }
] as Routes;
