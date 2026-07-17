import { Routes } from '@angular/router';
import { authGuard } from '@/app/core/guards/auth.guard';

export default [
    {
        path: '',
        canActivate: [authGuard],
        loadComponent: () => import('./journal-entry-list/journal-entry-list.component').then(m => m.JournalEntryListComponent)
    }
] as Routes;
