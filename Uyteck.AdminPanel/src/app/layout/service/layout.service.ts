import { Injectable, effect, signal, computed, PLATFORM_ID, inject } from '@angular/core';
import { isPlatformBrowser } from '@angular/common';

export interface LayoutConfig {
    preset: string;
    primary: string;
    surface: string | undefined | null;
    darkTheme: boolean;
    menuMode: string;
    fontSize: 'small' | 'medium' | 'large';
}

interface LayoutState {
    staticMenuDesktopInactive: boolean;
    overlayMenuActive: boolean;
    configSidebarVisible: boolean;
    mobileMenuActive: boolean;
    menuHoverActive: boolean;
    activePath: string | null;
    rightSidebarVisible: boolean;
    notificationPanelVisible: boolean;
    profilePanelVisible: boolean;
}

@Injectable({
    providedIn: 'root'
})
export class LayoutService {
    private platformId = inject(PLATFORM_ID);
    private readonly STORAGE_KEY = 'uyteck_layout_config';

    private readonly defaultConfig: LayoutConfig = {
        preset:    'Aura',
        primary:   'emerald',
        surface:   null,
        darkTheme: false,
        menuMode:  'static',
        fontSize:  'medium'
    };

    layoutConfig = signal<LayoutConfig>({ ...this.defaultConfig });

    layoutState = signal<LayoutState>({
        staticMenuDesktopInactive: false,
        overlayMenuActive:         false,
        configSidebarVisible:      false,
        mobileMenuActive:          false,
        menuHoverActive:           false,
        activePath:                null,
        rightSidebarVisible:       false,
        notificationPanelVisible:  false,
        profilePanelVisible:       false
    });

    theme           = computed(() => (this.layoutConfig().darkTheme ? 'light' : 'dark'));
    isSidebarActive = computed(() => this.layoutState().overlayMenuActive || this.layoutState().mobileMenuActive);
    isDarkTheme     = computed(() => this.layoutConfig().darkTheme);
    getPrimary      = computed(() => this.layoutConfig().primary);
    getSurface      = computed(() => this.layoutConfig().surface);
    isOverlay       = computed(() => this.layoutConfig().menuMode === 'overlay');
    transitionComplete = signal<boolean>(false);

    private initialized = false;

    constructor() {
        // ── Restore persisted config on startup ─────────────────────────────
        if (isPlatformBrowser(this.platformId)) {
            try {
                const saved = localStorage.getItem(this.STORAGE_KEY);
                if (saved) {
                    const parsed: Partial<LayoutConfig> = JSON.parse(saved);
                    this.layoutConfig.set({ ...this.defaultConfig, ...parsed });
                }
            } catch {
                /* ignore malformed JSON */
            }

            // Apply persisted font size and dark theme immediately (before first render)
            this.applyFontSize(this.layoutConfig().fontSize);
            this.toggleDarkMode(this.layoutConfig());
        }

        // ── Single effect: font size + persist + dark mode ───────────────────
        // • applyFontSize  → ALWAYS (no skip) so it re-fires after every
        //   layoutConfig change, including the one triggered by
        //   AppConfigurator.ngOnInit() → $t().use().
        // • localStorage   → ALWAYS (saving the same value on startup is harmless).
        // • handleDarkModeTransition → skipped on the very first run to avoid
        //   an unwanted view-transition animation on page load (toggleDarkMode
        //   is already called explicitly in the constructor above).
        effect(() => {
            const config = this.layoutConfig();

            if (isPlatformBrowser(this.platformId)) {
                this.applyFontSize(config.fontSize);
                localStorage.setItem(this.STORAGE_KEY, JSON.stringify(config));
            }

            if (this.initialized) {
                this.handleDarkModeTransition(config);
            } else {
                this.initialized = true;
            }
        });
    }

    // ── Dark mode ─────────────────────────────────────────────────────────────

    private handleDarkModeTransition(config: LayoutConfig): void {
        if ('startViewTransition' in document) {
            this.startViewTransition(config);
        } else {
            this.toggleDarkMode(config);
        }
    }

    private startViewTransition(config: LayoutConfig): void {
        (document as any).startViewTransition(() => {
            this.toggleDarkMode(config);
        });
    }

    toggleDarkMode(config?: LayoutConfig): void {
        const _config = config || this.layoutConfig();
        if (_config.darkTheme) {
            document.documentElement.classList.add('app-dark');
        } else {
            document.documentElement.classList.remove('app-dark');
        }
    }

    // ── Font size ─────────────────────────────────────────────────────────────

    private applyFontSize(size: 'small' | 'medium' | 'large'): void {
        // Primary mechanism: CSS class with !important in _core.scss.
        // This survives PrimeNG's $t().use() which replaces the html style attribute.
        const el = document.documentElement;
        el.classList.remove('app-fs-small', 'app-fs-medium', 'app-fs-large');
        el.classList.add(`app-fs-${size}`);

        // Fallback: inline style (may be cleared by PrimeNG but doesn't hurt to set)
        const sizeMap: Record<string, string> = { small: '13px', medium: '14px', large: '16px' };
        el.style.fontSize = sizeMap[size];
    }

    setFontSize(size: 'small' | 'medium' | 'large') {
        if (isPlatformBrowser(this.platformId)) {
            this.applyFontSize(size);
        }
        this.layoutConfig.update((config) => ({ ...config, fontSize: size }));
    }

    // ── Left sidebar (menu) ───────────────────────────────────────────────────

    onMenuToggle() {
        if (this.isOverlay()) {
            this.layoutState.update((prev) => ({ ...prev, overlayMenuActive: !prev.overlayMenuActive }));
        }
        if (this.isDesktop()) {
            this.layoutState.update((prev) => ({ ...prev, staticMenuDesktopInactive: !prev.staticMenuDesktopInactive }));
        } else {
            this.layoutState.update((prev) => ({ ...prev, mobileMenuActive: !prev.mobileMenuActive }));
        }
    }

    showConfigSidebar() {
        this.layoutState.update((prev) => ({ ...prev, configSidebarVisible: true }));
    }

    hideConfigSidebar() {
        this.layoutState.update((prev) => ({ ...prev, configSidebarVisible: false }));
    }

    // ── Right sidebar (Settings / Quick Panel) ────────────────────────────────

    toggleRightSidebar() {
        this.layoutState.update((prev) => ({
            ...prev,
            rightSidebarVisible:      !prev.rightSidebarVisible,
            notificationPanelVisible: false,
            profilePanelVisible:      false
        }));
    }

    closeRightSidebar() {
        this.layoutState.update((prev) => ({ ...prev, rightSidebarVisible: false }));
    }

    // ── Notification panel ────────────────────────────────────────────────────

    toggleNotificationPanel() {
        this.layoutState.update((prev) => ({
            ...prev,
            notificationPanelVisible: !prev.notificationPanelVisible,
            rightSidebarVisible:      false,
            profilePanelVisible:      false
        }));
    }

    closeNotificationPanel() {
        this.layoutState.update((prev) => ({ ...prev, notificationPanelVisible: false }));
    }

    // ── Profile panel ─────────────────────────────────────────────────────────

    toggleProfilePanel() {
        this.layoutState.update((prev) => ({
            ...prev,
            profilePanelVisible:      !prev.profilePanelVisible,
            rightSidebarVisible:      false,
            notificationPanelVisible: false
        }));
    }

    closeProfilePanel() {
        this.layoutState.update((prev) => ({ ...prev, profilePanelVisible: false }));
    }

    toggleDarkModeFromService() {
        this.layoutConfig.update((state) => ({ ...state, darkTheme: !state.darkTheme }));
    }

    // ── Utilities ─────────────────────────────────────────────────────────────

    isDesktop() {
        return window.innerWidth > 991;
    }

    isMobile() {
        return !this.isDesktop();
    }
}
