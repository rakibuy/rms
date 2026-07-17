import { Routes } from '@angular/router';
import { authGuard } from '@/app/core/guards/auth.guard';

export default [
    {
        path: '',
        canActivate: [authGuard],
        loadComponent: () => import('./tax-rule-list/tax-rule-list.component').then(m => m.TaxRuleListComponent)
    }
] as Routes;
