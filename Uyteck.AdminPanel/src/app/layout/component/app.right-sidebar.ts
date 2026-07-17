import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { LayoutService } from '@/app/layout/service/layout.service';
import { AppConfigurator } from './app.configurator';

@Component({
    selector: 'app-right-sidebar',
    standalone: true,
    imports: [CommonModule, AppConfigurator],
    template: `
        <!-- Overlay backdrop -->
        <div
            class="right-sidebar-overlay"
            [class.visible]="layoutService.layoutState().rightSidebarVisible"
            (click)="layoutService.closeRightSidebar()"
        ></div>

        <!-- Panel -->
        <div class="layout-right-sidebar" [class.active]="layoutService.layoutState().rightSidebarVisible">

            <!-- Header -->
            <div class="rsp-header">
                <div class="rsp-header-title">
                    <i class="pi pi-cog"></i>
                    <span>Settings</span>
                </div>
                <button class="rsp-close-btn" (click)="layoutService.closeRightSidebar()" title="Close">
                    <i class="pi pi-times"></i>
                </button>
            </div>

            <!-- ─── Appearance — full configurator ─── -->
            <div class="rsp-section">
                <div class="rsp-section-label">
                    <i class="pi pi-palette"></i>
                    <span>Appearance</span>
                </div>
                <div class="configurator-inline-wrap">
                    <app-configurator />
                </div>
            </div>

        </div>
    `,
    styles: [`
        /* Force the AppConfigurator to render inline (not as a topbar dropdown) */
        :host ::ng-deep .configurator-inline-wrap app-configurator {
            display:    block   !important;
            position:   static !important;
            width:      100%   !important;
            top:        auto   !important;
            right:      auto   !important;
            padding:    0      !important;
            background: transparent !important;
            border:     none   !important;
            box-shadow: none   !important;
            border-radius: 0  !important;
        }
    `]
})
export class AppRightSidebar {
    layoutService = inject(LayoutService);
}
