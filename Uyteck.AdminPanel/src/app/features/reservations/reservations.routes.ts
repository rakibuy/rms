import { Routes } from '@angular/router';
import { authGuard } from '@/app/core/guards/auth.guard';

export default [
    {
        path: '',
        canActivate: [authGuard],
        loadComponent: () => import('./reservation-list/reservation-list.component').then(m => m.ReservationListComponent)
    }
] as Routes;
