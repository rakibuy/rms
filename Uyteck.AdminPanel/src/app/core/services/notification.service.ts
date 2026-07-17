// ============================================================
// notification.service.ts
// Manages in-app notifications:
//   • HTTP calls to /api/notification
//   • Real-time push via SignalR /notification-hub
//   • Signal-based reactive state for the UI
// ============================================================
import { Injectable, inject, signal, computed, OnDestroy, effect, PLATFORM_ID } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import * as signalR from '@microsoft/signalr';
import { environment } from '@/environments/environment';
import { API } from '@/app/core/constants/api-endpoints';
import { ApiResponse } from '@/app/core/models/api-response.model';
import { AuthService } from '@/app/core/services/auth.service';

// ─── Models ──────────────────────────────────────────────────────────────────

export interface NotificationDto {
    id: number;
    title: string;
    message: string;
    notificationType: 'INFO' | 'SUCCESS' | 'WARNING' | 'ERROR' | 'SYSTEM';
    actionUrl?: string;
    icon?: string;
    isRead: boolean;
    readAt?: string;
    createdAt: string;
}

export interface NotificationPagedResult {
    items: NotificationDto[];
    totalCount: number;
    unreadCount: number;
    page: number;
    pageSize: number;
}

// ─── Service ─────────────────────────────────────────────────────────────────

@Injectable({ providedIn: 'root' })
export class NotificationService implements OnDestroy {
    private http        = inject(HttpClient);
    private authService = inject(AuthService);
    private platformId  = inject(PLATFORM_ID);

    private readonly base    = environment.apiBaseUrl;
    private readonly hubUrl  = environment.apiBaseUrl.replace('/api', '') + '/notification-hub';

    // ─── Reactive state ───────────────────────────────────────────────────────
    readonly notifications = signal<NotificationDto[]>([]);
    readonly totalCount    = signal<number>(0);
    readonly hasMore       = signal<boolean>(false);
    readonly isLoading     = signal<boolean>(false);

    readonly unreadCount   = computed(() =>
        this.notifications().filter(n => !n.isRead).length
    );

    private hubConnection: signalR.HubConnection | null = null;
    private currentPage = 1;
    private readonly pageSize = 20;

    constructor() {
        if (isPlatformBrowser(this.platformId)) {
            // Auto-connect when user logs in, disconnect on logout
            effect(() => {
                const user = this.authService.currentUser();
                if (user) {
                    this.connect(user.token);
                } else {
                    this.disconnect();
                    this.notifications.set([]);
                    this.totalCount.set(0);
                }
            });
        }
    }

    // ─── SignalR connection ───────────────────────────────────────────────────

    private connect(token: string): void {
        if (this.hubConnection?.state === signalR.HubConnectionState.Connected) return;

        this.hubConnection = new signalR.HubConnectionBuilder()
            .withUrl(this.hubUrl, {
                accessTokenFactory: () => token,
                // Use WebSockets first, fall back to Long Polling
                transport: signalR.HttpTransportType.WebSockets | signalR.HttpTransportType.LongPolling
            })
            .withAutomaticReconnect([0, 2000, 5000, 10000])
            .configureLogging(signalR.LogLevel.Warning)
            .build();

        // Listen for pushed notifications
        this.hubConnection.on('ReceiveNotification', (notification: NotificationDto) => {
            this.notifications.update(prev => [notification, ...prev]);
            this.totalCount.update(n => n + 1);
        });

        this.hubConnection
            .start()
            .then(() => {
                console.debug('[NotificationHub] Connected.');
                // Load initial notifications after connecting
                this.loadNotifications(true);
            })
            .catch(err => console.warn('[NotificationHub] Connection failed:', err));
    }

    private disconnect(): void {
        this.hubConnection?.stop().catch(() => {});
        this.hubConnection = null;
    }

    // ─── HTTP calls ───────────────────────────────────────────────────────────

    /** Load notifications. Pass reset=true to start from page 1. */
    async loadNotifications(reset = false): Promise<void> {
        if (this.isLoading()) return;

        if (reset) {
            this.currentPage = 1;
            this.notifications.set([]);
        }

        this.isLoading.set(true);

        try {
            const res = await firstValueFrom(
                this.http.get<ApiResponse<NotificationPagedResult>>(
                    `${this.base}${API.NOTIFICATIONS.BASE}?page=${this.currentPage}&pageSize=${this.pageSize}`
                )
            );

            if (res.success && res.data) {
                const incoming = res.data.items;
                if (reset) {
                    this.notifications.set(incoming);
                } else {
                    this.notifications.update(prev => [...prev, ...incoming]);
                }
                this.totalCount.set(res.data.totalCount);
                this.hasMore.set(this.notifications().length < res.data.totalCount);
                this.currentPage++;
            }
        } catch (err) {
            console.warn('[NotificationService] Failed to load notifications:', err);
        } finally {
            this.isLoading.set(false);
        }
    }

    /** Load the next page (infinite scroll). */
    async loadMore(): Promise<void> {
        if (!this.hasMore() || this.isLoading()) return;
        await this.loadNotifications(false);
    }

    /** Mark a single notification as read. */
    async markAsRead(id: number): Promise<void> {
        try {
            await firstValueFrom(
                this.http.put<ApiResponse<boolean>>(
                    `${this.base}${API.NOTIFICATIONS.MARK_READ(id)}`, {}
                )
            );
            this.notifications.update(prev =>
                prev.map(n => n.id === id ? { ...n, isRead: true, readAt: new Date().toISOString() } : n)
            );
        } catch (err) {
            console.warn('[NotificationService] markAsRead failed:', err);
        }
    }

    /** Mark all notifications as read. */
    async markAllAsRead(): Promise<void> {
        try {
            await firstValueFrom(
                this.http.put<ApiResponse<boolean>>(
                    `${this.base}${API.NOTIFICATIONS.MARK_ALL_READ}`, {}
                )
            );
            const now = new Date().toISOString();
            this.notifications.update(prev =>
                prev.map(n => ({ ...n, isRead: true, readAt: now }))
            );
        } catch (err) {
            console.warn('[NotificationService] markAllAsRead failed:', err);
        }
    }

    /** Soft-delete a notification. */
    async deleteNotification(id: number): Promise<void> {
        try {
            await firstValueFrom(
                this.http.delete<ApiResponse<boolean>>(
                    `${this.base}${API.NOTIFICATIONS.DELETE(id)}`
                )
            );
            this.notifications.update(prev => prev.filter(n => n.id !== id));
            this.totalCount.update(n => Math.max(0, n - 1));
        } catch (err) {
            console.warn('[NotificationService] delete failed:', err);
        }
    }

    // ─── Helpers ──────────────────────────────────────────────────────────────

    /** Map backend type to PrimeIcons icon class. */
    iconForType(type: string): string {
        const map: Record<string, string> = {
            SUCCESS: 'pi-check-circle',
            WARNING: 'pi-exclamation-triangle',
            ERROR:   'pi-times-circle',
            SYSTEM:  'pi-cog',
            INFO:    'pi-info-circle'
        };
        return map[type?.toUpperCase()] ?? 'pi-bell';
    }

    /** Relative time string (e.g. "2 min ago"). */
    timeAgo(dateStr: string): string {
        const diff = Date.now() - new Date(dateStr).getTime();
        const sec  = Math.floor(diff / 1000);
        if (sec < 60)   return `${sec}s ago`;
        const min  = Math.floor(sec / 60);
        if (min < 60)   return `${min} min ago`;
        const hr   = Math.floor(min / 60);
        if (hr  < 24)   return `${hr}h ago`;
        const day  = Math.floor(hr / 24);
        if (day < 7)    return `${day}d ago`;
        return new Date(dateStr).toLocaleDateString();
    }

    ngOnDestroy(): void {
        this.disconnect();
    }
}
