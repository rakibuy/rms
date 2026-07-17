import { Component, inject, input, output, OnInit, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { CheckboxModule } from 'primeng/checkbox';
import { TooltipModule } from 'primeng/tooltip';
import { MenuService } from '../services/menu.service';
import { MenuCategoryService } from '../services/menu-category.service';
import { MenuDto, MenuCategoryDto, CreateMenuDto, UpdateMenuDto, MenuType } from '../models/menu.models';
import { ToastService } from '@/app/core/services/toast.service';

const MENU_TYPE_OPTIONS: { label: string; value: MenuType; icon: string; desc: string }[] = [
    { label: 'Parent',   value: 'PARENT',   icon: 'pi pi-folder',        desc: 'Section header — no URL' },
    { label: 'Child',    value: 'CHILD',    icon: 'pi pi-angle-right',   desc: 'Page link under a parent' },
    { label: 'External', value: 'EXTERNAL', icon: 'pi pi-external-link', desc: 'Opens external URL' }
];

export interface IconOption { label: string; value: string; }

const PI_ICONS: string[] = [
    'pi pi-home','pi pi-th-large','pi pi-bars','pi pi-list','pi pi-table',
    'pi pi-sitemap','pi pi-objects-column','pi pi-folder','pi pi-folder-open',
    'pi pi-inbox','pi pi-file','pi pi-file-pdf','pi pi-file-excel','pi pi-file-word',
    'pi pi-file-edit','pi pi-copy','pi pi-paperclip','pi pi-bookmark',
    'pi pi-users','pi pi-user','pi pi-user-plus','pi pi-user-minus','pi pi-user-edit',
    'pi pi-id-card','pi pi-address-book','pi pi-graduation-cap','pi pi-briefcase',
    'pi pi-cog','pi pi-wrench','pi pi-sliders-h','pi pi-sliders-v','pi pi-filter',
    'pi pi-sort','pi pi-search','pi pi-refresh','pi pi-sync','pi pi-history',
    'pi pi-undo','pi pi-redo','pi pi-spinner',
    'pi pi-chart-bar','pi pi-chart-line','pi pi-chart-pie','pi pi-chart-scatter',
    'pi pi-shield','pi pi-lock','pi pi-lock-open','pi pi-key','pi pi-eye',
    'pi pi-eye-slash','pi pi-ban','pi pi-flag',
    'pi pi-bell','pi pi-envelope','pi pi-send','pi pi-comment','pi pi-comments',
    'pi pi-calendar','pi pi-clock','pi pi-globe','pi pi-map-marker','pi pi-map',
    'pi pi-external-link','pi pi-link',
    'pi pi-check','pi pi-check-circle','pi pi-times','pi pi-times-circle',
    'pi pi-plus','pi pi-plus-circle','pi pi-minus','pi pi-pencil','pi pi-trash',
    'pi pi-info-circle','pi pi-question-circle','pi pi-exclamation-triangle',
    'pi pi-star','pi pi-heart','pi pi-tag','pi pi-tags','pi pi-share',
    'pi pi-download','pi pi-upload','pi pi-cloud','pi pi-cloud-upload','pi pi-cloud-download',
    'pi pi-database','pi pi-server','pi pi-desktop','pi pi-mobile','pi pi-tablet',
    'pi pi-print','pi pi-camera','pi pi-image','pi pi-images','pi pi-video',
    'pi pi-play','pi pi-pause','pi pi-stop','pi pi-volume-up','pi pi-volume-down',
    'pi pi-credit-card','pi pi-money-bill','pi pi-wallet','pi pi-shopping-cart',
    'pi pi-shopping-bag','pi pi-box','pi pi-truck','pi pi-ticket','pi pi-building',
    'pi pi-book','pi pi-palette','pi pi-power-off','pi pi-sign-in','pi pi-sign-out',
    'pi pi-arrow-right','pi pi-arrow-left','pi pi-arrow-up','pi pi-arrow-down',
    'pi pi-chevron-right','pi pi-angle-right','pi pi-angle-left','pi pi-angle-up',
    'pi pi-angle-down','pi pi-thumbs-up','pi pi-thumbs-down',
    'pi pi-circle','pi pi-circle-fill','pi pi-stop-circle',
];

export const ICON_OPTIONS: IconOption[] = PI_ICONS.map(v => ({
    label: v.replace('pi pi-', ''),
    value: v
}));

@Component({
    selector: 'app-menu-form',
    standalone: true,
    imports: [
        CommonModule, ReactiveFormsModule,
        ButtonModule, InputTextModule, SelectModule, CheckboxModule, TooltipModule
    ],
    template: `
    <form [formGroup]="form" (ngSubmit)="onSubmit()" class="menu-form">

        <!-- Title -->
        <div class="field">
            <label>Title <span class="req">*</span></label>
            <input pInputText formControlName="title" placeholder="e.g. Dashboard"
                   [class.ng-dirty]="isInvalid('title')" class="w-full" />
            @if (isInvalid('title')) {
                <small class="err">Title is required.</small>
            }
        </div>

        <!-- Menu Type -->
        <div class="field">
            <label>Menu Type <span class="req">*</span></label>
            <p-select formControlName="menuType" [options]="menuTypeOptions"
                      optionLabel="label" optionValue="value"
                      placeholder="Select type" styleClass="w-full" (onChange)="onTypeChange()">
                <ng-template #selectedItem let-opt>
                    <div class="flex items-center gap-2">
                        <i [class]="opt.icon"></i><span>{{ opt.label }}</span>
                    </div>
                </ng-template>
                <ng-template #item let-opt>
                    <div class="flex items-center gap-2 py-1">
                        <i [class]="opt.icon" style="width:1rem"></i>
                        <div>
                            <div class="font-medium text-sm">{{ opt.label }}</div>
                            <div class="text-xs text-muted-color">{{ opt.desc }}</div>
                        </div>
                    </div>
                </ng-template>
            </p-select>
        </div>

        <!-- URL — hidden for PARENT -->
        @if (form.get('menuType')?.value !== 'PARENT') {
            <div class="field">
                <label>
                    URL <span class="req">*</span>
                    @if (form.get('menuType')?.value === 'EXTERNAL') {
                        <span class="hint">(full URL, e.g. https://…)</span>
                    } @else {
                        <span class="hint">(route path, e.g. /users)</span>
                    }
                </label>
                <input pInputText formControlName="url" class="w-full"
                       [placeholder]="form.get('menuType')?.value === 'EXTERNAL' ? 'https://example.com' : '/path/to/page'"
                       [class.ng-dirty]="isInvalid('url')" />
                @if (isInvalid('url')) {
                    <small class="err">URL is required.</small>
                }
            </div>
        }

        <!-- Icon picker -->
        <div class="field">
            <label>Icon</label>
            <p-select formControlName="icon" [options]="iconOptions"
                      optionLabel="label" optionValue="value"
                      placeholder="Choose an icon…" [filter]="true" filterBy="label"
                      [showClear]="true" styleClass="w-full">
                <ng-template #selectedItem let-opt>
                    <div class="flex items-center gap-2">
                        <i [class]="opt.value" style="font-size:1rem;width:1.2rem;text-align:center"></i>
                        <code class="text-xs">{{ opt.value }}</code>
                    </div>
                </ng-template>
                <ng-template #item let-opt>
                    <div class="flex items-center gap-2">
                        <i [class]="opt.value" style="font-size:1.1rem;width:1.4rem;text-align:center"></i>
                        <span class="text-sm">{{ opt.label }}</span>
                    </div>
                </ng-template>
            </p-select>
            @if (form.get('icon')?.value) {
                <div class="icon-preview-bar">
                    <i [class]="form.get('icon')?.value" class="icon-preview-big"></i>
                    <span class="text-xs text-muted-color">Preview</span>
                </div>
            }
        </div>

        <!-- Category -->
        <div class="field">
            <label>Category
                <span class="hint">(used to group menus in the sidebar)</span>
            </label>
            <p-select formControlName="categoryId" [options]="categories()"
                      optionLabel="name" optionValue="id"
                      placeholder="Select category…" [showClear]="true"
                      [filter]="true" filterBy="name" styleClass="w-full">
                <ng-template #selectedItem let-opt>
                    <div class="flex items-center gap-2">
                        <i [class]="opt.icon || 'pi pi-folder'" style="opacity:.7"></i>
                        <span>{{ opt.name }}</span>
                    </div>
                </ng-template>
                <ng-template #item let-opt>
                    <div class="flex items-center gap-2 py-1">
                        <i [class]="opt.icon || 'pi pi-folder'" style="width:1rem;opacity:.7"></i>
                        <div>
                            <div class="font-medium text-sm">{{ opt.name }}</div>
                            @if (opt.description) {
                                <div class="text-xs text-muted-color">{{ opt.description }}</div>
                            }
                        </div>
                    </div>
                </ng-template>
            </p-select>
        </div>

        <!-- Parent Menu — only for CHILD/EXTERNAL -->
        @if (form.get('menuType')?.value !== 'PARENT') {
            <div class="field">
                <label>Parent Menu
                    <span class="hint">(optional — groups this menu under a section)</span>
                </label>
                <p-select formControlName="parentMenuId" [options]="parentMenuOptions()"
                          optionLabel="title" optionValue="id"
                          placeholder="None (top-level)" [showClear]="true"
                          [filter]="true" filterBy="title" styleClass="w-full">
                    <ng-template #item let-opt>
                        <div class="flex items-center gap-2">
                            <i [class]="opt.icon || 'pi pi-folder'" style="opacity:.6;width:1rem"></i>
                            <span class="text-sm">{{ opt.title }}</span>
                        </div>
                    </ng-template>
                </p-select>
            </div>
        }

        <!-- Display Order -->
        <div class="field">
            <label>Display Order <span class="hint">(lower = shown first)</span></label>
            <input pInputText formControlName="displayOrder" type="number"
                   min="0" class="w-full" placeholder="0" />
        </div>

        <!-- Active toggle — only on edit -->
        @if (menu()) {
            <div class="field-inline">
                <p-checkbox formControlName="isActive" binary id="menuActive" />
                <label for="menuActive" class="cursor-pointer">
                    Active <span class="hint">(inactive menus are hidden from sidebar)</span>
                </label>
            </div>
        }

        <!-- Buttons -->
        <div class="form-footer">
            <p-button label="Cancel" severity="secondary" [outlined]="true"
                      (onClick)="cancelled.emit()" [disabled]="saving()" />
            <p-button type="submit" [label]="menu() ? 'Update Menu' : 'Create Menu'"
                      icon="pi pi-check" [loading]="saving()" />
        </div>
    </form>
    `,
    styles: [`
        .menu-form { display: flex; flex-direction: column; gap: 1rem; padding-top: .5rem; }
        .field { display: flex; flex-direction: column; gap: .25rem; }
        .field label { font-size: .875rem; font-weight: 500; color: var(--text-color); }
        .req { color: #ef4444; margin-left: .1rem; }
        .hint { font-weight: 400; font-size: .75rem; color: var(--text-color-secondary); margin-left: .3rem; }
        .err { font-size: .75rem; color: #ef4444; }
        .field-inline {
            display: flex; align-items: center; gap: .5rem;
            padding: .5rem .75rem; border-radius: 8px;
            background: var(--surface-ground);
        }
        .field-inline label { font-size: .875rem; margin: 0; }
        .form-footer {
            display: flex; justify-content: flex-end; gap: .5rem;
            padding-top: .75rem; border-top: 1px solid var(--surface-border);
        }
        .icon-preview-bar {
            display: flex; align-items: center; gap: .5rem; margin-top: .35rem;
            padding: .4rem .75rem; border-radius: 8px;
            background: var(--surface-ground); border: 1px solid var(--surface-border);
        }
        .icon-preview-big { font-size: 1.4rem; color: var(--p-primary-color); }
        :host ::ng-deep input.ng-dirty.ng-invalid { border-color: #ef4444; }
    `]
})
export class MenuFormComponent implements OnInit {
    menu     = input<MenuDto | null>(null);
    allMenus = input<MenuDto[]>([]);
    saved     = output<void>();
    cancelled = output<void>();

    private fb         = inject(FormBuilder);
    private menuSvc    = inject(MenuService);
    private catSvc     = inject(MenuCategoryService);
    private toast      = inject(ToastService);

    saving            = signal(false);
    categories        = signal<MenuCategoryDto[]>([]);
    parentMenuOptions = signal<MenuDto[]>([]);

    readonly menuTypeOptions = MENU_TYPE_OPTIONS;
    readonly iconOptions     = ICON_OPTIONS;

    form = this.fb.group({
        title:        ['', [Validators.required, Validators.minLength(2), Validators.maxLength(80)]],
        menuType:     ['CHILD' as MenuType, Validators.required],
        url:          [''],
        icon:         ['' as string | null],
        categoryId:   [null as number | null],
        parentMenuId: [null as number | null],
        displayOrder: [0, [Validators.min(0)]],
        isActive:     [true]
    });

    ngOnInit(): void {
        this.catSvc.getAll().subscribe(res => {
            if (res.success) this.categories.set(res.data);
        });

        const m = this.menu();
        this.parentMenuOptions.set(
            this.allMenus().filter(mm => mm.menuType === 'PARENT' && (!m || mm.id !== m.id))
        );

        if (m) {
            this.form.patchValue({
                title:        m.title,
                menuType:     m.menuType,
                url:          m.url,
                icon:         m.icon,
                categoryId:   m.categoryId ?? null,
                parentMenuId: m.parentMenuId,
                displayOrder: m.displayOrder,
                isActive:     m.isActive
            });
        }
        this.updateUrlValidator();
    }

    onTypeChange(): void {
        this.updateUrlValidator();
        if (this.form.get('menuType')?.value === 'PARENT') {
            this.form.get('url')?.setValue('');
            this.form.get('parentMenuId')?.setValue(null);
        }
    }

    private updateUrlValidator(): void {
        const urlCtrl = this.form.get('url')!;
        if (this.form.get('menuType')?.value === 'PARENT') {
            urlCtrl.clearValidators();
        } else {
            urlCtrl.setValidators([Validators.required]);
        }
        urlCtrl.updateValueAndValidity();
    }

    isInvalid(field: string): boolean {
        const c = this.form.get(field);
        return !!(c?.invalid && (c.dirty || c.touched));
    }

    onSubmit(): void {
        this.form.markAllAsTouched();
        if (this.form.invalid) return;

        this.saving.set(true);
        const v = this.form.value;
        const m = this.menu();

        const dto: CreateMenuDto | UpdateMenuDto = {
            title:        v.title!,
            url:          v.menuType === 'PARENT' ? '' : (v.url ?? ''),
            icon:         v.icon ?? '',
            menuType:     v.menuType as MenuType,
            categoryId:   v.categoryId ?? null,
            parentMenuId: v.menuType === 'PARENT' ? null : (v.parentMenuId ?? null),
            displayOrder: v.displayOrder ?? 0,
            ...(m ? { isActive: !!v.isActive } : {})
        };

        const req = m
            ? this.menuSvc.update(m.id, dto as UpdateMenuDto)
            : this.menuSvc.create(dto as CreateMenuDto);

        req.subscribe({
            next: res => {
                if (res.success) this.saved.emit();
                else this.toast.error(res.message ?? 'Operation failed.');
                this.saving.set(false);
            },
            error: () => { this.toast.error('Operation failed.'); this.saving.set(false); }
        });
    }
}
