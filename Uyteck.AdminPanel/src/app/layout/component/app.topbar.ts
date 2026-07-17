import { Component, inject } from '@angular/core';
import { MenuItem } from 'primeng/api';
import { RouterModule } from '@angular/router';
import { CommonModule } from '@angular/common';
import { StyleClassModule } from 'primeng/styleclass';
import { AppConfigurator } from './app.configurator';
import { LayoutService } from '@/app/layout/service/layout.service';
import { NotificationService } from '@/app/core/services/notification.service';

@Component({
    selector: 'app-topbar',
    standalone: true,
    imports: [RouterModule, CommonModule, StyleClassModule, AppConfigurator],
    template: `
        <div class="layout-topbar">
            <div class="layout-topbar-logo-container">
                <button class="layout-menu-button layout-topbar-action" (click)="layoutService.onMenuToggle()">
                    <i class="pi pi-bars"></i>
                </button>
                <a class="layout-topbar-logo" routerLink="/">
                    <img src="/Logo/icon.png" alt="UYTech Ltd." class="uyteck-logo-icon" />
                    <span>UYTech Ltd.</span>
                </a>
            </div>

            <div class="layout-topbar-actions">
                <div class="layout-config-menu">
                    <button type="button" class="layout-topbar-action"
                            (click)="toggleDarkMode()"
                            [title]="layoutService.isDarkTheme() ? 'Switch to Light Mode' : 'Switch to Dark Mode'">
                        <i [ngClass]="{ 'pi': true, 'pi-moon': layoutService.isDarkTheme(), 'pi-sun': !layoutService.isDarkTheme() }"></i>
                    </button>
                    <!-- Hidden AppConfigurator used by the topbar (kept for pStyleClass toggle) -->
                    <div class="relative">
                        <app-configurator />
                    </div>
                </div>

                <!-- Mobile ellipsis toggle -->
                <button class="layout-topbar-menu-button layout-topbar-action"
                        pStyleClass="@next"
                        enterFromClass="hidden"
                        enterActiveClass="animate-scalein"
                        leaveToClass="hidden"
                        leaveActiveClass="animate-fadeout"
                        [hideOnOutsideClick]="true">
                    <i class="pi pi-ellipsis-v"></i>
                </button>

                <div class="layout-topbar-menu hidden lg:block">
                    <div class="layout-topbar-menu-content">

                        <!-- Notifications -->
                        <div class="relative">
                            <button
                                type="button"
                                class="layout-topbar-action"
                                (click)="layoutService.toggleNotificationPanel()"
                                title="Notifications"
                            >
                                <i class="pi pi-bell"></i>
                                @if (notifService.unreadCount() > 0) {
                                    <span class="notif-badge">{{ notifService.unreadCount() > 99 ? '99+' : notifService.unreadCount() }}</span>
                                }
                                <span>Notifications</span>
                            </button>
                        </div>

                        <!-- Settings -->
                        <button
                            type="button"
                            class="layout-topbar-action"
                            (click)="layoutService.toggleRightSidebar()"
                            title="Settings"
                        >
                            <i class="pi pi-cog"></i>
                            <span>Settings</span>
                        </button>

                        <!-- Profile -->
                        <button
                            type="button"
                            class="layout-topbar-action"
                            (click)="layoutService.toggleProfilePanel()"
                            title="Profile"
                        >
                            <i class="pi pi-user"></i>
                            <span>Profile</span>
                        </button>

                    </div>
                </div>
            </div>
        </div>
    `
})
export class AppTopbar {
    items!: MenuItem[];

    layoutService = inject(LayoutService);
    notifService  = inject(NotificationService);

    toggleDarkMode() {
        this.layoutService.layoutConfig.update((state) => ({
            ...state,
            darkTheme: !state.darkTheme
        }));
    }
}
