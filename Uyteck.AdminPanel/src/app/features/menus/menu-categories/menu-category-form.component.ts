import { Component, inject, input, output, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { TextareaModule } from 'primeng/textarea';
import { InputNumberModule } from 'primeng/inputnumber';
import { CheckboxModule } from 'primeng/checkbox';
import { SelectModule } from 'primeng/select';
import { MenuCategoryService } from '../services/menu-category.service';
import { MenuCategoryDto, CreateMenuCategoryDto, UpdateMenuCategoryDto } from '../models/menu.models';
import { ToastService } from '@/app/core/services/toast.service';
import { PRIMENG_ICON_OPTIONS } from '@/app/core/constants/primeng-icons';

@Component({
    selector: 'app-menu-category-form',
    standalone: true,
    imports: [
        CommonModule, ReactiveFormsModule,
        ButtonModule, InputTextModule, TextareaModule,
        InputNumberModule, CheckboxModule, SelectModule
    ],
    template: `
        <form [formGroup]="form" (ngSubmit)="onSubmit()" class="flex flex-col gap-4 pt-2">

            <!-- Name -->
            <div>
                <label class="block text-sm font-medium mb-1">
                    Name <span class="text-red-500">*</span>
                </label>
                <input pInputText formControlName="name" class="w-full"
                       placeholder="e.g. Main Navigation" />
                @if (isInvalid('name')) {
                    <small class="text-red-500 text-xs">Category name is required.</small>
                }
            </div>

            <!-- Icon picker -->
            <div>
                <label class="block text-sm font-medium mb-1">Icon</label>
                <div class="icon-picker-row">
                    <!-- Searchable icon dropdown -->
                    <p-select
                        formControlName="icon"
                        [options]="iconOptions"
                        optionLabel="label"
                        optionValue="value"
                        placeholder="Choose an icon..."
                        [filter]="true"
                        filterBy="label"
                        [showClear]="true"
                        styleClass="flex-1"
                        [virtualScroll]="true"
                        [virtualScrollItemSize]="40"
                    >
                        <!-- Each option row: icon preview + name -->
                        <ng-template #item let-opt>
                            <div class="icon-option-row">
                                <i [class]="opt.value" class="icon-opt-preview"></i>
                                <span class="icon-opt-label">{{ opt.label }}</span>
                            </div>
                        </ng-template>
                        <!-- Selected value display -->
                        <ng-template #selectedItem let-opt>
                            @if (opt) {
                                <div class="icon-option-row">
                                    <i [class]="opt.value" class="icon-opt-preview"></i>
                                    <span class="icon-opt-label">{{ opt.label }}</span>
                                </div>
                            }
                        </ng-template>
                    </p-select>

                    <!-- Live preview box -->
                    <div class="icon-live-preview"
                         [title]="form.get('icon')?.value || 'No icon selected'">
                        @if (form.get('icon')?.value) {
                            <i [class]="form.get('icon')?.value" class="icon-live-i"></i>
                        } @else {
                            <i class="pi pi-image icon-live-placeholder"></i>
                        }
                    </div>
                </div>
                <small class="text-muted-color text-xs mt-1 block">
                    Search by name — e.g. "home", "user", "cog"
                </small>
            </div>

            <!-- Description -->
            <div>
                <label class="block text-sm font-medium mb-1">Description</label>
                <textarea pTextarea formControlName="description" rows="3"
                          class="w-full"
                          placeholder="Brief description of this category..."></textarea>
            </div>

            <!-- Display Order -->
            <div>
                <label class="block text-sm font-medium mb-1">Display Order</label>
                <p-inputnumber formControlName="displayOrder"
                               [min]="0" [max]="9999"
                               styleClass="w-full" inputStyleClass="w-full"
                               [showButtons]="true" />
            </div>

            <!-- Is Active (edit only) -->
            @if (category()) {
                <div class="flex items-center gap-2">
                    <p-checkbox formControlName="isActive" [binary]="true" inputId="isActive" />
                    <label for="isActive" class="text-sm font-medium cursor-pointer">Active</label>
                </div>
            }

            <!-- Footer -->
            <div class="flex justify-end gap-2 pt-2 border-t border-surface-200 dark:border-surface-700">
                <p-button label="Cancel" severity="secondary" [outlined]="true"
                          (onClick)="cancelled.emit()" [disabled]="saving()" />
                <p-button type="submit"
                          [label]="category() ? 'Update' : 'Create'"
                          icon="pi pi-check"
                          [loading]="saving()" />
            </div>

        </form>
    `,
    styles: [`
        /* ── Icon picker row ─────────────────── */
        .icon-picker-row {
            display: flex;
            align-items: center;
            gap: .5rem;
        }

        /* ── Live preview box ───────────────── */
        .icon-live-preview {
            width: 2.6rem;
            height: 2.6rem;
            flex-shrink: 0;
            border-radius: 8px;
            border: 1.5px solid var(--surface-border);
            background: var(--surface-ground);
            display: flex;
            align-items: center;
            justify-content: center;
            transition: border-color .2s;
        }
        .icon-live-i { font-size: 1.15rem; color: var(--p-primary-color); }
        .icon-live-placeholder { font-size: 1rem; opacity: .3; }

        /* ── Dropdown item row ──────────────── */
        .icon-option-row {
            display: flex;
            align-items: center;
            gap: .55rem;
        }
        .icon-opt-preview {
            font-size: .95rem;
            width: 1.1rem;
            text-align: center;
            color: var(--p-primary-color);
            flex-shrink: 0;
        }
        .icon-opt-label {
            font-size: .82rem;
            color: var(--text-color);
        }
    `]
})
export class MenuCategoryFormComponent implements OnInit {
    category  = input<MenuCategoryDto | null>(null);
    saved     = output<void>();
    cancelled = output<void>();

    private fb          = inject(FormBuilder);
    private categorySvc = inject(MenuCategoryService);
    private toast       = inject(ToastService);

    saving      = signal(false);
    iconOptions = PRIMENG_ICON_OPTIONS;

    form = this.fb.group({
        name:         ['', Validators.required],
        icon:         [null as string | null],
        description:  [''],
        displayOrder: [0 as number | null],
        isActive:     [true]
    });

    ngOnInit(): void {
        const c = this.category();
        if (c) {
            this.form.patchValue({
                name:         c.name,
                icon:         c.icon ?? null,
                description:  c.description ?? '',
                displayOrder: c.displayOrder,
                isActive:     c.isActive
            });
        }
    }

    isInvalid(field: string): boolean {
        const ctrl = this.form.get(field);
        return !!(ctrl?.invalid && (ctrl.dirty || ctrl.touched));
    }

    onSubmit(): void {
        if (this.form.invalid) { this.form.markAllAsTouched(); return; }
        this.saving.set(true);

        const v = this.form.value;
        const c = this.category();

        if (c) {
            const dto: UpdateMenuCategoryDto = {
                name:         v.name!,
                icon:         v.icon ?? undefined,
                description:  v.description || undefined,
                displayOrder: v.displayOrder ?? undefined,
                isActive:     v.isActive ?? true
            };
            this.categorySvc.update(c.id, dto).subscribe({
                next: res => {
                    if (res.success) this.saved.emit();
                    else this.toast.error(res.message);
                    this.saving.set(false);
                },
                error: () => { this.toast.error('Update failed.'); this.saving.set(false); }
            });
        } else {
            const dto: CreateMenuCategoryDto = {
                name:         v.name!,
                icon:         v.icon ?? undefined,
                description:  v.description || undefined,
                displayOrder: v.displayOrder ?? undefined
            };
            this.categorySvc.create(dto).subscribe({
                next: res => {
                    if (res.success) this.saved.emit();
                    else this.toast.error(res.message);
                    this.saving.set(false);
                },
                error: () => { this.toast.error('Create failed.'); this.saving.set(false); }
            });
        }
    }
}
