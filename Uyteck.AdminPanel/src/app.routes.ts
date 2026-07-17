import { Routes } from '@angular/router';
import { AppLayout } from './app/layout/component/app.layout';
import { DashboardComponent } from './app/features/dashboard/dashboard.component';
import { Notfound } from './app/pages/notfound/notfound';
import { Access } from './app/pages/auth/access';
import { authGuard } from './app/core/guards/auth.guard';

export const appRoutes: Routes = [
    {
        path: '',
        component: AppLayout,
        canActivate: [authGuard],
        children: [
            { path: '', component: DashboardComponent, pathMatch: 'full' },
            { path: '', loadChildren: () => import('./app/features/features.routes') }
        ]
    },
    { path: 'auth',           loadChildren: () => import('./app/features/auth/auth.routes') },
    // Public digital menu / QR "Scan & Order" — genuinely unauthenticated, outside the admin shell/authGuard.
    { path: 'menu/:branchId', loadChildren: () => import('./app/features/public-menu/public-menu.routes') },
    // Public payment page (Phase 13) — genuinely unauthenticated, same pattern as menu/:branchId above.
    { path: 'pay/:orderId',  loadChildren: () => import('./app/features/public-payment/public-payment.routes') },
    { path: 'access-denied',  component: Access },    // Step 14: permission guard redirect target
    { path: 'notfound',       component: Notfound },
    { path: '**',             redirectTo: '/notfound' }
];
