import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { LayoutService } from '@/app/layout/service/layout.service';
import { NotificationService, NotificationDto } from '@/app/core/services/notification.service';

@Component({
    selector: 'app-notification-panel',
    standalone: true,
    imports: [CommonModule, RouterModule],
    template: `
        <!-- Overlay backdrop -->
        <div
            class="right-sidebar-overlay"
            [class.visible]="layoutService.layoutState().notificationPanelVisible"
            (click)="layoutService.closeNotificationPanel()"
        ></div>

        <!-- Panel -->
        <div class="layout-right-sidebar" [class.active]="layoutService.layoutState().notificationPanelVisible">

            <!-- Header -->
            <div class="rsp-header">
                <div class="rsp-header-title">
                    <i class="pi pi-bell"></i>
                    <span>Notifications</span>
                    @if (notifService.unreadCount() > 0) {
                        <span class="notif-count-badge">{{ notifService.unreadCount() }}</span>
                    }
                </div>
                <div class="flex items-center gap-2">
                    @if (notifService.unreadCount() > 0) {
                        <button class="mark-all-read-btn" (click)="markAllRead()">Mark all read</button>
                    }
                    <button class="rsp-close-btn" (click)="layoutService.closeNotificationPanel()" title="Close">
                        <i class="pi pi-times"></i>
                    </button>
                </div>
            </div>

            <!-- ─── Body ─── -->
            <div class="rsp-section rsp-notifications">

                <!-- Loading skeleton -->
                @if (notifService.isLoading() && notifService.notifications().length === 0) {
                    <div class="notif-list">
                        @for (i of [1,2,3]; track i) {
                            <div class="notif-item notif-skeleton">
                                <div class="notif-icon-skeleton"></div>
                                <div class="notif-body-skeleton">
                                    <div class="sk-line sk-title"></div>
                                    <div class="sk-line sk-msg"></div>
                                    <div class="sk-line sk-time"></div>
                                </div>
                            </div>
                        }
                    </div>
                }

                <!-- Empty state -->
                @if (!notifService.isLoading() && notifService.notifications().length === 0) {
                    <div class="notif-empty">
                        <i class="pi pi-bell-slash"></i>
                        <p>No notifications yet</p>
                    </div>
                }

                <!-- Notification list -->
                @if (notifService.notifications().length > 0) {
                    <div class="notif-list">
                        @for (notif of notifService.notifications(); track notif.id) {
                            <div
                                class="notif-item"
                                [class.unread]="!notif.isRead"
                                (click)="onNotifClick(notif)"
                                [attr.title]="notif.title"
                            >
                                <div class="notif-icon" [ngClass]="'notif-icon--' + notif.notificationType.toLowerCase()">
                                    <i [class]="'pi ' + (notif.icon || notifService.iconForType(notif.notificationType))"></i>
                                </div>
                                <div class="notif-body">
                                    <p class="notif-title">{{ notif.title }}</p>
                                    <p class="notif-msg">{{ notif.message }}</p>
                                    <span class="notif-time">{{ notifService.timeAgo(notif.createdAt) }}</span>
                                </div>
                                <div class="notif-actions">
                                    @if (!notif.isRead) {
                                        <span class="unread-dot" title="Unread"></span>
                                    }
                                    <button
                                        class="notif-delete-btn"
                                        (click)="deleteNotif($event, notif.id)"
                                        title="Dismiss"
                                    >
                                        <i class="pi pi-times"></i>
                                    </button>
                                </div>
                            </div>
                        }

                        <!-- Load more -->
                        @if (notifService.hasMore()) {
                            <button
                                class="load-more-btn"
                                (click)="loadMore()"
                                [disabled]="notifService.isLoading()"
                            >
                                @if (notifService.isLoading()) {
                                    <i class="pi pi-spin pi-spinner"></i>
                                } @else {
                                    Load more
                                }
                            </button>
                        }
                    </div>
                }
            </div>

        </div>
    `,
    styles: [`
        /* ── Count badge ── */
        .notif-count-badge {
            background-color: var(--primary-color);
            color: var(--primary-contrast-color);
            border-radius: 999px;
            font-size: 0.65rem;
            font-weight: 700;
            min-width: 1.25rem;
            height: 1.25rem;
            display: inline-flex;
            align-items: center;
            justify-content: center;
            padding: 0 0.3rem;
        }

        /* ── Mark all read button ── */
        .mark-all-read-btn {
            background: transparent;
            border: none;
            color: var(--primary-color);
            font-size: 0.6875rem;
            font-weight: 600;
            cursor: pointer;
            padding: 0 0.25rem;
            text-decoration: underline;
            text-underline-offset: 2px;
        }

        /* ── Notification item ── */
        .notif-item {
            display: flex;
            align-items: flex-start;
            gap: 0.75rem;
            padding: 0.875rem 1rem;
            border-bottom: 1px solid var(--surface-border, #e5e7eb);
            cursor: pointer;
            transition: background 0.15s;
            position: relative;
        }

        .notif-item:hover { background: var(--surface-hover, #f9fafb); }
        .notif-item.unread { background: color-mix(in srgb, var(--primary-color) 5%, transparent); }

        /* ── Notification icon ── */
        .notif-icon {
            flex-shrink: 0;
            width: 2rem;
            height: 2rem;
            border-radius: 50%;
            display: flex;
            align-items: center;
            justify-content: center;
            font-size: 0.875rem;
        }

        .notif-icon--info    { background: #dbeafe; color: #1d4ed8; }
        .notif-icon--success { background: #dcfce7; color: #16a34a; }
        .notif-icon--warning { background: #fef9c3; color: #ca8a04; }
        .notif-icon--error   { background: #fee2e2; color: #dc2626; }
        .notif-icon--system  { background: #f3e8ff; color: #7c3aed; }

        /* ── Notification body ── */
        .notif-body { flex: 1; min-width: 0; }

        .notif-title {
            font-size: 0.8125rem;
            font-weight: 600;
            margin: 0 0 0.2rem;
            color: var(--text-color, #111827);
            white-space: nowrap;
            overflow: hidden;
            text-overflow: ellipsis;
        }

        .notif-msg {
            font-size: 0.75rem;
            color: var(--text-color-secondary, #6b7280);
            margin: 0 0 0.25rem;
            display: -webkit-box;
            -webkit-line-clamp: 2;
            -webkit-box-orient: vertical;
            overflow: hidden;
        }

        .notif-time {
            font-size: 0.6875rem;
            color: var(--text-color-secondary, #9ca3af);
        }

        /* ── Actions (unread dot + delete) ── */
        .notif-actions {
            display: flex;
            flex-direction: column;
            align-items: center;
            gap: 0.35rem;
            flex-shrink: 0;
        }

        .unread-dot {
            width: 0.5rem;
            height: 0.5rem;
            border-radius: 50%;
            background: var(--primary-color);
            display: block;
        }

        .notif-delete-btn {
            background: transparent;
            border: none;
            color: var(--text-color-secondary, #9ca3af);
            cursor: pointer;
            font-size: 0.625rem;
            padding: 0.15rem;
            border-radius: 4px;
            opacity: 0;
            transition: opacity 0.15s, color 0.15s;
        }

        .notif-item:hover .notif-delete-btn { opacity: 1; }
        .notif-delete-btn:hover { color: var(--red-500, #ef4444); }

        /* ── Load more ── */
        .load-more-btn {
            display: block;
            width: 100%;
            padding: 0.75rem;
            background: transparent;
            border: none;
            color: var(--primary-color);
            font-size: 0.8125rem;
            font-weight: 500;
            cursor: pointer;
            border-top: 1px solid var(--surface-border, #e5e7eb);
        }

        .load-more-btn:hover { background: var(--surface-hover, #f9fafb); }
        .load-more-btn:disabled { opacity: 0.5; cursor: default; }

        /* ── Empty state ── */
        .notif-empty {
            display: flex;
            flex-direction: column;
            align-items: center;
            justify-content: center;
            padding: 3rem 1rem;
            color: var(--text-color-secondary, #9ca3af);
        }

        .notif-empty i { font-size: 2.5rem; margin-bottom: 0.75rem; }
        .notif-empty p { font-size: 0.875rem; margin: 0; }

        /* ── Loading skeleton ── */
        .notif-skeleton { cursor: default; }
        .notif-skeleton:hover { background: transparent; }

        .notif-icon-skeleton {
            flex-shrink: 0;
            width: 2rem;
            height: 2rem;
            border-radius: 50%;
            background: var(--surface-border, #e5e7eb);
            animation: pulse 1.5s ease-in-out infinite;
        }

        .notif-body-skeleton { flex: 1; }

        .sk-line {
            background: var(--surface-border, #e5e7eb);
            border-radius: 4px;
            animation: pulse 1.5s ease-in-out infinite;
        }

        .sk-title { height: 0.75rem; width: 60%; margin-bottom: 0.4rem; }
        .sk-msg   { height: 0.625rem; width: 90%; margin-bottom: 0.4rem; }
        .sk-time  { height: 0.5rem; width: 30%; }

        @keyframes pulse {
            0%, 100% { opacity: 1; }
            50%       { opacity: 0.5; }
        }
    `]
})
export class AppNotificationPanel {
    layoutService = inject(LayoutService);
    notifService  = inject(NotificationService);

    onNotifClick(notif: NotificationDto): void {
        if (!notif.isRead) {
            this.notifService.markAsRead(notif.id);
        }
        if (notif.actionUrl) {
            this.layoutService.closeNotificationPanel();
            // Navigation handled by RouterModule if needed
        }
    }

    deleteNotif(event: Event, id: number): void {
        event.stopPropagation();
        this.notifService.deleteNotification(id);
    }

    markAllRead(): void {
        this.notifService.markAllAsRead();
    }

    loadMore(): void {
        this.notifService.loadMore();
    }
}
