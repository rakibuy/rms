import { Routes } from '@angular/router';
import { authGuard } from '@/app/core/guards/auth.guard';

export default [
    {
        path: '',
        canActivate: [authGuard],
        loadComponent: () => import('./recipe-list/recipe-list.component').then(m => m.RecipeListComponent)
    }
] as Routes;
