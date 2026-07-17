import { Routes } from '@angular/router';
import { authGuard } from '@/app/core/guards/auth.guard';

export default [
    {
        path: '',
        canActivate: [authGuard],
        loadComponent: () => import('./stock-transfer-list/stock-transfer-list.component').then(m => m.StockTransferListComponent)
    }
] as Routes;
