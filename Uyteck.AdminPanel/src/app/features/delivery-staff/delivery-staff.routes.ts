import { Routes } from '@angular/router';
import { authGuard } from '@/app/core/guards/auth.guard';

export default [
    {
        path: '',
        canActivate: [authGuard],
        loadComponent: () => import('./delivery-staff-list/delivery-staff-list.component').then(m => m.DeliveryStaffListComponent)
    }
] as Routes;
