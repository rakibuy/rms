// ============================================================
// confirm-dialog.component.ts
// Reusable confirm dialog using PrimeNG ConfirmDialog.
// Usage: inject ConfirmationService and call confirm().
// ============================================================
import { Component } from '@angular/core';
import { ConfirmDialogModule } from 'primeng/confirmdialog';

@Component({
    selector: 'app-confirm-dialog',
    standalone: true,
    imports: [ConfirmDialogModule],
    template: `<p-confirmDialog />`
})
export class ConfirmDialogComponent {}
