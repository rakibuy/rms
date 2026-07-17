// ============================================================
// recipe-form.component.ts – Create / Edit recipe with ingredient builder
// ============================================================
import { Component, inject, input, output, OnInit, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormArray, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { TextareaModule } from 'primeng/textarea';
import { SelectModule } from 'primeng/select';
import { InputNumberModule } from 'primeng/inputnumber';
import { CheckboxModule } from 'primeng/checkbox';
import { RecipeService } from '../services/recipe.service';
import { RecipeDto, CreateRecipeDto, RecipeIngredientInputDto } from '../models/recipe.models';
import { MenuItemService } from '@/app/features/menu-items/services/menu-item.service';
import { MenuItemDto } from '@/app/features/menu-items/models/menu-item.models';
import { RawMaterialService } from '@/app/features/raw-materials/services/raw-material.service';
import { RawMaterialDto } from '@/app/features/raw-materials/models/raw-material.models';
import { ToastService } from '@/app/core/services/toast.service';

@Component({
    selector: 'app-recipe-form',
    standalone: true,
    imports: [CommonModule, ReactiveFormsModule, ButtonModule, TextareaModule, SelectModule, InputNumberModule, CheckboxModule],
    template: `
        <form [formGroup]="form" (ngSubmit)="onSubmit()" class="flex flex-col gap-4 pt-2">

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                    <label class="block text-sm font-medium mb-1">Menu Item *</label>
                    <p-select
                        formControlName="menuItemId"
                        [options]="menuItemOptions()"
                        optionLabel="name"
                        optionValue="id"
                        placeholder="Select a menu item"
                        [disabled]="!!recipe()"
                        [filter]="true"
                        filterBy="name"
                        styleClass="w-full"
                    />
                    @if (isInvalid('menuItemId')) {
                        <small class="text-red-500 text-xs">Menu item is required.</small>
                    }
                </div>
                <div>
                    <label class="block text-sm font-medium mb-1">Preparation Time (minutes)</label>
                    <p-inputnumber formControlName="preparationTimeMinutes" [min]="1" styleClass="w-full" inputStyleClass="w-full" />
                </div>
            </div>

            <div>
                <label class="block text-sm font-medium mb-1">Instructions</label>
                <textarea pTextarea formControlName="instructions" rows="2" class="w-full" placeholder="Preparation instructions"></textarea>
            </div>

            <!-- Ingredients -->
            <div>
                <div class="flex items-center justify-between mb-2">
                    <label class="block text-sm font-medium">Ingredients *</label>
                    <p-button type="button" label="Add Ingredient" icon="pi pi-plus" size="small" [text]="true" (onClick)="addIngredient()" />
                </div>
                @if (ingredients.length === 0) {
                    <div class="text-xs text-muted-color italic">At least one ingredient is required.</div>
                }
                <div class="flex flex-col gap-2">
                    @for (ingredient of ingredients.controls; track $index) {
                        <div [formGroup]="asGroup(ingredient)" class="flex items-center gap-2">
                            <p-select
                                formControlName="rawMaterialId"
                                [options]="rawMaterialOptions()"
                                optionLabel="name"
                                optionValue="id"
                                placeholder="Raw material"
                                [filter]="true"
                                filterBy="name"
                                styleClass="flex-1"
                            />
                            <p-inputnumber formControlName="quantity" mode="decimal" [minFractionDigits]="0" [maxFractionDigits]="3"
                                           [min]="0.001" placeholder="Qty" styleClass="w-28" inputStyleClass="w-full" />
                            <p-button type="button" icon="pi pi-trash" size="small" severity="danger" [text]="true" (onClick)="removeIngredient($index)" />
                        </div>
                    }
                </div>
            </div>

            <!-- Food cost preview -->
            @if (menuItemPrice() !== null) {
                <div class="flex items-center justify-between p-3 rounded-md bg-surface-50 dark:bg-surface-800 text-sm">
                    <span class="text-surface-600 dark:text-surface-300">Menu Price: <strong>{{ menuItemPrice() }}</strong></span>
                    <span class="text-surface-600 dark:text-surface-300">Estimated Food Cost: <strong class="text-primary">{{ estimatedFoodCost().toFixed(2) }}</strong></span>
                </div>
            }

            <div class="flex items-center gap-2">
                <p-checkbox formControlName="isActive" binary id="isActive" />
                <label for="isActive" class="text-sm cursor-pointer">Active</label>
            </div>

            <div class="flex justify-end gap-2 pt-2 border-t border-surface-200 dark:border-surface-700">
                <p-button label="Cancel" severity="secondary" [outlined]="true"
                          (onClick)="cancelled.emit()" [disabled]="saving()" />
                <p-button type="submit" [label]="recipe() ? 'Update' : 'Create'"
                          icon="pi pi-check" [loading]="saving()" />
            </div>

        </form>
    `
})
export class RecipeFormComponent implements OnInit {
    recipe    = input<RecipeDto | null>(null);
    saved     = output<void>();
    cancelled = output<void>();

    private fb          = inject(FormBuilder);
    private recipeSvc   = inject(RecipeService);
    private menuItemSvc = inject(MenuItemService);
    private rawMaterialSvc = inject(RawMaterialService);
    private toast       = inject(ToastService);

    saving = signal(false);
    menuItemOptions   = signal<MenuItemDto[]>([]);
    rawMaterialOptions = signal<RawMaterialDto[]>([]);

    form = this.fb.group({
        menuItemId:             [null as number | null, Validators.required],
        preparationTimeMinutes: [null as number | null],
        instructions:            [''],
        isActive:                [true],
        ingredients:             this.fb.array([])
    });

    get ingredients(): FormArray {
        return this.form.get('ingredients') as FormArray;
    }

    asGroup(control: any): FormGroup {
        return control as FormGroup;
    }

    menuItemPrice = computed(() => {
        const r = this.recipe();
        return r ? r.menuItemPrice : null;
    });

    estimatedFoodCost = computed(() => {
        const materials = this.rawMaterialOptions();
        const values = this.ingredients.value as RecipeIngredientInputDto[];
        return (values ?? []).reduce((sum, i) => {
            const material = materials.find(m => m.id === i.rawMaterialId);
            const cost = material ? material.costPerUnit : 0;
            return sum + (i.quantity || 0) * cost;
        }, 0);
    });

    ngOnInit(): void {
        this.loadLookups();

        const r = this.recipe();
        if (r) {
            this.form.patchValue({
                menuItemId:             r.menuItemId,
                preparationTimeMinutes: r.preparationTimeMinutes,
                instructions:            r.instructions ?? '',
                isActive:                r.isActive
            });
            for (const ing of r.ingredients) {
                this.ingredients.push(this.buildIngredientGroup({ rawMaterialId: ing.rawMaterialId, quantity: ing.quantity }));
            }
        }
    }

    private loadLookups(): void {
        this.menuItemSvc.getAll().subscribe({ next: res => { if (res.success) this.menuItemOptions.set(res.data); } });
        this.rawMaterialSvc.getPaged({ page: 1, pageSize: 500, sortField: 'name', sortOrder: 1 }).subscribe({
            next: res => { if (res.success) this.rawMaterialOptions.set(res.data.items); }
        });
    }

    private buildIngredientGroup(i?: RecipeIngredientInputDto): FormGroup {
        return this.fb.group({
            rawMaterialId: [i?.rawMaterialId ?? null, Validators.required],
            quantity:      [i?.quantity ?? 0, [Validators.required, Validators.min(0.001)]]
        });
    }

    addIngredient(): void {
        this.ingredients.push(this.buildIngredientGroup());
    }

    removeIngredient(index: number): void {
        this.ingredients.removeAt(index);
    }

    isInvalid(field: string): boolean {
        const c = this.form.get(field);
        return !!(c?.invalid && (c.dirty || c.touched));
    }

    onSubmit(): void {
        if (this.form.invalid || this.ingredients.length === 0) {
            this.form.markAllAsTouched();
            if (this.ingredients.length === 0) this.toast.error('At least one ingredient is required.');
            return;
        }
        this.saving.set(true);
        const v = this.form.value;
        const r = this.recipe();

        const dto: CreateRecipeDto = {
            menuItemId:             v.menuItemId!,
            preparationTimeMinutes: v.preparationTimeMinutes ?? undefined,
            instructions:            v.instructions || undefined,
            isActive:                !!v.isActive,
            ingredients:             (v.ingredients as RecipeIngredientInputDto[]) ?? []
        };

        const req = r
            ? this.recipeSvc.update(r.id, dto)
            : this.recipeSvc.create(dto);

        req.subscribe({
            next: res => {
                if (res.success) this.saved.emit();
                else this.toast.error(res.message);
                this.saving.set(false);
            },
            error: () => { this.toast.error('Operation failed.'); this.saving.set(false); }
        });
    }
}
