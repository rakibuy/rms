import { Routes } from '@angular/router';
import { authGuard } from '@/app/core/guards/auth.guard';

export default [
    {
        path: '',
        canActivate: [authGuard],
        loadComponent: () => import('./system-backup-list/system-backup-list.component').then(m => m.SystemBackupListComponent)
    }
] as Routes;
