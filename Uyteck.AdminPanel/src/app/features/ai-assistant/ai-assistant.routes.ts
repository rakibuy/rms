// ============================================================
// ai-assistant.routes.ts – Lazy-loaded routes for AI assistant
// ============================================================
import { Routes } from '@angular/router';
import { authGuard } from '@/app/core/guards/auth.guard';

export default [
    {
        path: '',
        canActivate: [authGuard],
        loadComponent: () =>
            import('./knowledge-assistant/knowledge-assistant.component')
                .then(m => m.KnowledgeAssistantComponent)
    }
] as Routes;
