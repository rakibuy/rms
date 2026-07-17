// ============================================================
// app.menu.ts
// Left sidebar navigation — menus grouped by category.
// Each category header is a clickable toggle that collapses/
// expands the menus within it. State persists in localStorage.
// ============================================================
import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { MenuItem } from 'primeng/api';
import { AppMenuitem } from './app.menuitem';
import { AuthService } from '@/app/core/services/auth.service';
import { AuthApiService } from '@/app/features/auth/services/auth-api.service';
import { MenuService } from '@/app/features/menus/services/menu.service';
import { MenuDto } from '@/app/features/menus/models/menu.models';

// ── Category icon map — same pattern as permission-grid ──────────────────────
const CATEGORY_ICONS: Record<string, string> = {
    'dashboard':       'pi pi-home',
    'user management': 'pi pi-users',
    'administration':  'pi pi-shield',
    'reports':         'pi pi-chart-bar',
    'analytics':       'pi pi-chart-line',
    'notifications':   'pi pi-bell',
    'ai tools':        'pi pi-sparkles',
    'other':           'pi pi-folder',
};

function iconForCategory(name: string): string {
    return CATEGORY_ICONS[name.toLowerCase()] ?? 'pi pi-folder';
}

// localStorage key
const STORAGE_KEY = 'sidebar_collapsed_cats';

interface CategoryGroup {
    label:     string;
    icon:      string;
    items:     MenuItem[];
    collapsed: boolean;
}

@Component({
    selector: 'app-menu',
    standalone: true,
    imports: [CommonModule, AppMenuitem, RouterModule],
    template: `
    <ul class="layout-menu">

        <!-- ── Dynamic category sections ──────────────────────── -->
        @for (group of groups(); track group.label) {
            <li class="layout-root-menuitem">

                <!-- Clickable category header -->
                <button class="cat-toggle-btn" type="button"
                        (click)="toggleCategory(group.label)">
                    <span class="cat-header-left">
                        <i [class]="group.icon" class="cat-icon"></i>
                        <span class="layout-menuitem-root-text">{{ group.label }}</span>
                    </span>
                    <i class="pi pi-angle-down cat-chevron"
                       [class.cat-chevron--open]="!group.collapsed"></i>
                </button>

                <!-- Collapsible menu list -->
                <ul class="layout-root-submenulist cat-items"
                    [class.cat-items--collapsed]="group.collapsed">
                    @for (child of group.items; track child.label) {
                        <li app-menuitem [item]="child" [root]="false"></li>
                    }
                </ul>
            </li>
        }

        <!-- ── Account section (always visible, no toggle) ─────── -->
        <li class="menu-separator"></li>
        <li class="layout-root-menuitem">
            <div class="layout-menuitem-root-text cat-static-label">Tools</div>
            <ul class="layout-root-submenulist">
                <li app-menuitem [item]="fileManagerItem" [root]="false"></li>
                <li app-menuitem [item]="emailTemplatesItem" [root]="false"></li>
                <li app-menuitem [item]="smsItem" [root]="false"></li>
                <li app-menuitem [item]="whatsAppItem" [root]="false"></li>
            </ul>
        </li>
        <li class="menu-separator"></li>
        <li class="layout-root-menuitem">
            <div class="layout-menuitem-root-text cat-static-label">Account</div>
            <ul class="layout-root-submenulist">
                <li app-menuitem [item]="profileItem" [root]="false"></li>
                <li app-menuitem [item]="logoutItem" [root]="false"></li>
            </ul>
        </li>

    </ul>
    `,
    styles: [`
        /* ── Category toggle button ──────────────────────────────── */
        .cat-toggle-btn {
            display: flex;
            align-items: center;
            justify-content: space-between;
            width: 100%;
            background: transparent;
            border: none;
            cursor: pointer;
            padding: 1rem 0.75rem 0.375rem;
            border-radius: 0.5rem;
            transition: background 0.15s;
            text-align: left;
        }
        .cat-toggle-btn:hover {
            background: var(--surface-hover);
        }
        .cat-header-left {
            display: flex;
            align-items: center;
            gap: 0.45rem;
        }
        .cat-icon {
            font-size: 0.75rem;
            color: var(--text-color-secondary);
            opacity: 0.75;
            flex-shrink: 0;
        }

        /* Neutralise global padding on the root-text when inside the button */
        .cat-toggle-btn .layout-menuitem-root-text {
            padding: 0 !important;
            display: inline !important;
        }

        /* Static label used for the Account section */
        .cat-static-label {
            padding: 1rem 0.75rem 0.375rem !important;
        }

        /* ── Chevron ────────────────────────────────────────────── */
        .cat-chevron {
            font-size: 0.7rem;
            color: var(--text-color-secondary);
            transition: transform 0.25s ease;
            transform: rotate(-90deg);   /* pointing right → collapsed */
            flex-shrink: 0;
        }
        .cat-chevron--open {
            transform: rotate(0deg);     /* pointing down  → expanded  */
        }

        /* ── Collapsible item list ───────────────────────────────── */
        .cat-items {
            overflow: hidden;
            max-height: 1200px;
            transition: max-height 0.42s ease-in-out;
        }
        .cat-items--collapsed {
            max-height: 0 !important;
            transition: max-height 0.28s cubic-bezier(0, 1, 0, 1);
        }
    `]
})
export class AppMenu implements OnInit {
    private authSvc    = inject(AuthService);
    private authApiSvc = inject(AuthApiService);
    private menuSvc    = inject(MenuService);

    groups = signal<CategoryGroup[]>([]);

    readonly fileManagerItem: MenuItem = {
        label:      'File Manager',
        icon:       'pi pi-fw pi-folder-open',
        routerLink: ['/file-manager']
    };

    readonly emailTemplatesItem: MenuItem = {
        label:      'Email Templates',
        icon:       'pi pi-fw pi-envelope',
        routerLink: ['/email-templates']
    };

    readonly smsItem: MenuItem = {
        label:      'SMS Gateway',
        icon:       'pi pi-fw pi-mobile',
        routerLink: ['/sms']
    };

    readonly whatsAppItem: MenuItem = {
        label:      'WhatsApp',
        icon:       'pi pi-fw pi-whatsapp',
        routerLink: ['/whatsapp']
    };

    readonly profileItem: MenuItem = {
        label:      'My Profile',
        icon:       'pi pi-fw pi-user',
        routerLink: ['/profile']
    };

    readonly logoutItem: MenuItem = {
        label: 'Logout',
        icon:  'pi pi-fw pi-sign-out',
        command: () => this.logout()
    };

    ngOnInit(): void {
        this.menuSvc.getUserMenus().subscribe({
            next: res => {
                this.groups.set(this.buildGroups(res.success ? (res.data ?? []) : []));
            },
            error: () => {
                this.groups.set([]);
            }
        });
    }

    // ── Toggle & persistence ───────────────────────────────────────────────

    toggleCategory(label: string): void {
        this.groups.update(gs => {
            const collapsed = this.loadCollapsed();
            const grp = gs.find(g => g.label === label);
            if (!grp) return gs;
            grp.collapsed = !grp.collapsed;
            grp.collapsed ? collapsed.add(label) : collapsed.delete(label);
            this.saveCollapsed(collapsed);
            return [...gs];   // new array reference → triggers change detection
        });
    }

    private loadCollapsed(): Set<string> {
        try {
            return new Set<string>(
                JSON.parse(localStorage.getItem(STORAGE_KEY) ?? '[]')
            );
        } catch {
            return new Set<string>();
        }
    }

    private saveCollapsed(set: Set<string>): void {
        localStorage.setItem(STORAGE_KEY, JSON.stringify([...set]));
    }

    // ── Build category groups ──────────────────────────────────────────────

    private buildGroups(menus: MenuDto[]): CategoryGroup[] {
        if (!menus.length) return [];

        const collapsed = this.loadCollapsed();

        const parents = menus
            .filter(m => m.menuType === 'PARENT' || !m.parentMenuId)
            .sort((a, b) => a.displayOrder - b.displayOrder);

        // Build child map from flat list (fallback when subMenus not populated)
        const childMap = new Map<number, MenuDto[]>();
        menus
            .filter(m => m.menuType !== 'PARENT' && m.parentMenuId != null)
            .forEach(m => {
                if (!childMap.has(m.parentMenuId!)) childMap.set(m.parentMenuId!, []);
                childMap.get(m.parentMenuId!)!.push(m);
            });

        // Group parents by categoryName, preserving order of first appearance
        const catMap  = new Map<string, MenuDto[]>();
        const catOrder: string[] = [];

        for (const parent of parents) {
            const key = parent.categoryName?.trim() || 'Other';
            if (!catMap.has(key)) {
                catMap.set(key, []);
                catOrder.push(key);
            }
            catMap.get(key)!.push(parent);
        }

        const groups: CategoryGroup[] = [];

        for (const catName of catOrder) {
            const catParents = catMap.get(catName)!;
            const items: MenuItem[] = [];

            for (const parent of catParents) {
                const subs = (
                    parent.subMenus?.length
                        ? parent.subMenus
                        : childMap.get(parent.id) ?? []
                ).sort((a, b) => a.displayOrder - b.displayOrder);

                for (const child of subs) {
                    items.push(this.toMenuItem(child));
                }

                // Parent with no children — include as a direct link
                if (!subs.length && parent.url) {
                    items.push(this.toMenuItem(parent));
                }
            }

            if (items.length) {
                groups.push({
                    label:     catName,
                    icon:      iconForCategory(catName),
                    items,
                    collapsed: collapsed.has(catName)
                });
            }
        }

        // Orphans (non-parent menus with no parent in the list)
        const orphans = menus.filter(m => m.menuType !== 'PARENT' && !m.parentMenuId);
        if (orphans.length) {
            const label = 'Other';
            groups.push({
                label,
                icon:      iconForCategory(label),
                items:     orphans.map(m => this.toMenuItem(m)),
                collapsed: collapsed.has(label)
            });
        }

        return groups;
    }

    private toMenuItem(m: MenuDto): MenuItem {
        return {
            label:      m.title,
            icon:       m.icon || 'pi pi-fw pi-circle',
            routerLink: m.menuType !== 'EXTERNAL' ? [m.url] : undefined,
            url:        m.menuType === 'EXTERNAL'  ? m.url  : undefined
        };
    }

    logout(): void {
        this.authApiSvc.logout().subscribe({ error: () => {} });
        this.authSvc.logout();
    }
}
