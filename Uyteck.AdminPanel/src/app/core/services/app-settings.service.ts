/**
 * App Settings Service
 * Previously managed font size via a separate 'uyteck_font_size' localStorage key.
 * Font size (and all other layout settings) are now fully managed by LayoutService
 * under the unified 'uyteck_layout_config' key — so this service no longer needs
 * to do anything on startup.
 */
import { Injectable } from '@angular/core';

export type FontSize = 'small' | 'medium' | 'large';

@Injectable({ providedIn: 'root' })
export class AppSettingsService {

    /** Cleans up the legacy key and lets LayoutService handle everything. */
    initSettings(): void {
        // Remove the old separate font-size key so it never overrides the
        // unified layout config that LayoutService restores from localStorage.
        localStorage.removeItem('uyteck_font_size');
    }
}
