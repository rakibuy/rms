import { Component, computed, effect, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { ToastModule } from 'primeng/toast';
import { AppTopbar } from './app.topbar';
import { AppSidebar } from './app.sidebar';
import { AppFooter } from './app.footer';
import { AppRightSidebar } from './app.right-sidebar';
import { AppNotificationPanel } from './app.notification-panel';
import { AppProfilePanel } from './app.profile-panel';
import { LayoutService } from '@/app/layout/service/layout.service';

@Component({
    selector: 'app-layout',
    standalone: true,
    imports: [
        CommonModule, RouterModule, ToastModule,
        AppTopbar, AppSidebar, AppFooter,
        AppRightSidebar, AppNotificationPanel, AppProfilePanel
    ],
    template: `
        <div class="layout-wrapper" [ngClass]="containerClass()">
            <app-topbar></app-topbar>
            <app-sidebar></app-sidebar>
            <div class="layout-main-container" [class.layout-right-sidebar-open]="anyPanelOpen()">
                <div class="layout-main">
                    <router-outlet></router-outlet>
                </div>
                <app-footer></app-footer>
            </div>
            <app-right-sidebar></app-right-sidebar>
            <app-notification-panel></app-notification-panel>
            <app-profile-panel></app-profile-panel>
            <div class="layout-mask" (click)="onMaskClick()"></div>
            <p-toast position="top-right" />
        </div>
    `
})
export class AppLayout {
    layoutService = inject(LayoutService);

    constructor() {
        effect(() => {
            const state = this.layoutService.layoutState();
            if (state.mobileMenuActive) {
                document.body.classList.add('blocked-scroll');
            } else {
                document.body.classList.remove('blocked-scroll');
            }
        });
    }

    onMaskClick() {
        this.layoutService.layoutState.update((state) => ({
            ...state,
            overlayMenuActive: false,
            mobileMenuActive:  false
        }));
    }

    anyPanelOpen = computed(() => {
        const s = this.layoutService.layoutState();
        return s.rightSidebarVisible || s.notificationPanelVisible || s.profilePanelVisible;
    });

    containerClass = computed(() => {
        const config = this.layoutService.layoutConfig();
        const state  = this.layoutService.layoutState();
        return {
            'layout-overlay':         config.menuMode === 'overlay',
            'layout-static':          config.menuMode === 'static',
            'layout-static-inactive': state.staticMenuDesktopInactive && config.menuMode === 'static',
            'layout-overlay-active':  state.overlayMenuActive,
            'layout-mobile-active':   state.mobileMenuActive
        };
    });
}
