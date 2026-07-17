// ============================================================
// menu-item-form.component.ts – Create / Edit menu item
// Fields + image upload + repeatable variant editor + addon multi-select
// ============================================================
import { Component, inject, input, output, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormArray, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { TextareaModule } from 'primeng/textarea';
import { SelectModule } from 'primeng/select';
import { InputNumberModule } from 'primeng/inputnumber';
import { CheckboxModule } from 'primeng/checkbox';
import { MultiSelectModule } from 'primeng/multiselect';
import { MenuItemService } from '../services/menu-item.service';
import {
    MenuItemDto, CreateMenuItemDto, MenuItemVariantInputDto,
    MENU_ITEM_AVAILABILITY_OPTIONS
} from '../models/menu-item.models';
import { MenuCategoryService } from '@/app/features/menu-categories/services/menu-category.service';
import { MenuCategoryDto } from '@/app/features/menu-categories/models/menu-category.models';
import { BranchService } from '@/app/features/branches/services/branch.service';
import { BranchDto } from '@/app/features/branches/models/branch.models';
import { AddonService } from '@/app/features/addons/services/addon.service';
import { AddonDto } from '@/app/features/addons/models/addon.models';
import { FileManagerService } from '@/app/features/file-manager/services/file.service';
import { ToastService } from '@/app/core/services/toast.service';
import { environment } from '@/environments/environment';

@Component({
    selector: 'app-menu-item-form',
    standalone: true,
    imports: [
        CommonModule, ReactiveFormsModule, ButtonModule, InputTextModule, TextareaModule,
        SelectModule, InputNumberModule, CheckboxModule, MultiSelectModule
    ],
    template: `
        <form [formGroup]="form" (ngSubmit)="onSubmit()" class="flex flex-col gap-4 pt-2">

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                    <label class="block text-sm font-medium mb-1">Item Name *</label>
                    <input pInputText formControlName="name" class="w-full" placeholder="e.g. Chicken Burger" />
                    @if (isInvalid('name')) {
                        <small class="text-red-500 text-xs">Item name is required.</small>
                    }
                </div>
                <div>
                    <label class="block text-sm font-medium mb-1">Category *</label>
                    <p-select
                        formControlName="categoryId"
                        [options]="categoryOptions()"
                        optionLabel="name"
                        optionValue="id"
                        placeholder="Select a category"
                        [filter]="true"
                        filterBy="name"
                        styleClass="w-full"
                    />
                    @if (isInvalid('categoryId')) {
                        <small class="text-red-500 text-xs">Category is required.</small>
                    }
                </div>
            </div>

            <div>
                <label class="block text-sm font-medium mb-1">Description</label>
                <textarea pTextarea formControlName="description" rows="2"
                          class="w-full" placeholder="Item description"></textarea>
            </div>

            <!-- Image upload -->
            <div>
                <label class="block text-sm font-medium mb-1">Image</label>
                <div class="flex items-center gap-3">
                    @if (imagePreview()) {
                        <img [src]="imagePreview()" alt="Preview"
                             class="w-16 h-16 object-cover rounded-md border border-surface-200 dark:border-surface-700" />
                    } @else {
                        <div class="w-16 h-16 flex items-center justify-center rounded-md border border-dashed border-surface-300 dark:border-surface-600 text-muted-color">
                            <i class="pi pi-image"></i>
                        </div>
                    }
                    <div class="flex flex-col gap-1">
                        <p-button type="button" label="Upload Image" icon="pi pi-upload" size="small"
                                  [outlined]="true" [loading]="uploading()" (onClick)="fileInput.click()" />
                        <small class="text-muted-color text-xs">JPG, PNG, GIF, or WEBP</small>
                    </div>
                    <input #fileInput type="file" class="hidden" accept="image/*" (change)="onImageSelected($event)" />
                </div>
            </div>

            <div class="grid grid-cols-2 sm:grid-cols-4 gap-4">
                <div>
                    <label class="block text-sm font-medium mb-1">Price *</label>
                    <p-inputnumber formControlName="price" mode="decimal" [minFractionDigits]="2" [maxFractionDigits]="2"
                                   [min]="0" styleClass="w-full" inputStyleClass="w-full" />
                </div>
                <div>
                    <label class="block text-sm font-medium mb-1">Cost Price</label>
                    <p-inputnumber formControlName="costPrice" mode="decimal" [minFractionDigits]="2" [maxFractionDigits]="2"
                                   [min]="0" styleClass="w-full" inputStyleClass="w-full" />
                </div>
                <div>
                    <label class="block text-sm font-medium mb-1">Tax %</label>
                    <p-inputnumber formControlName="taxPercent" mode="decimal" [minFractionDigits]="2" [maxFractionDigits]="2"
                                   [min]="0" [max]="100" styleClass="w-full" inputStyleClass="w-full" />
                </div>
                <div>
                    <label class="block text-sm font-medium mb-1">VAT %</label>
                    <p-inputnumber formControlName="vatPercent" mode="decimal" [minFractionDigits]="2" [maxFractionDigits]="2"
                                   [min]="0" [max]="100" styleClass="w-full" inputStyleClass="w-full" />
                </div>
            </div>

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                    <label class="block text-sm font-medium mb-1">Availability</label>
                    <p-select
                        formControlName="availability"
                        [options]="availabilityOptions"
                        optionLabel="label"
                        optionValue="value"
                        styleClass="w-full"
                    />
                </div>
                <div>
                    <label class="block text-sm font-medium mb-1">Branch</label>
                    <p-select
                        formControlName="branchId"
                        [options]="branchOptions()"
                        optionLabel="name"
                        optionValue="id"
                        placeholder="All Branches"
                        [showClear]="true"
                        [filter]="true"
                        filterBy="name"
                        styleClass="w-full"
                    />
                </div>
            </div>

            <!-- Variants -->
            <div>
                <div class="flex items-center justify-between mb-2">
                    <label class="block text-sm font-medium">Variants</label>
                    <p-button type="button" label="Add Variant" icon="pi pi-plus" size="small" [text]="true" (onClick)="addVariant()" />
                </div>
                @if (variants.length === 0) {
                    <div class="text-xs text-muted-color italic">No variants — item uses the base price above.</div>
                }
                <div class="flex flex-col gap-2">
                    @for (variant of variants.controls; track $index) {
                        <div [formGroup]="asGroup(variant)" class="flex items-center gap-2">
                            <input pInputText formControlName="name" placeholder="e.g. Small" class="flex-1" />
                            <p-inputnumber formControlName="price" mode="decimal" [minFractionDigits]="2" [maxFractionDigits]="2"
                                           [min]="0" placeholder="Price" styleClass="w-32" inputStyleClass="w-full" />
                            <div class="flex items-center gap-1">
                                <p-checkbox formControlName="isDefault" binary [inputId]="'variant-default-' + $index" />
                                <label [for]="'variant-default-' + $index" class="text-xs cursor-pointer whitespace-nowrap">Default</label>
                            </div>
                            <p-button type="button" icon="pi pi-trash" size="small" severity="danger" [text]="true" (onClick)="removeVariant($index)" />
                        </div>
                    }
                </div>
            </div>

            <!-- Add-ons -->
            <div>
                <label class="block text-sm font-medium mb-1">Add-ons</label>
                <p-multiselect
                    formControlName="addonIds"
                    [options]="addonOptions()"
                    optionLabel="name"
                    optionValue="id"
                    placeholder="Select available add-ons"
                    styleClass="w-full"
                    [showClear]="true"
                    display="chip"
                />
            </div>

            <div class="flex items-center gap-2">
                <p-checkbox formControlName="isActive" binary id="isActive" />
                <label for="isActive" class="text-sm cursor-pointer">Active</label>
            </div>

            <div class="flex justify-end gap-2 pt-2 border-t border-surface-200 dark:border-surface-700">
                <p-button label="Cancel" severity="secondary" [outlined]="true"
                          (onClick)="cancelled.emit()" [disabled]="saving()" />
                <p-button type="submit" [label]="item() ? 'Update' : 'Create'"
                          icon="pi pi-check" [loading]="saving()" />
            </div>

        </form>
    `
})
export class MenuItemFormComponent implements OnInit {
    item      = input<MenuItemDto | null>(null);
    saved     = output<void>();
    cancelled = output<void>();

    private fb          = inject(FormBuilder);
    private itemSvc      = inject(MenuItemService);
    private categorySvc  = inject(MenuCategoryService);
    private branchSvc    = inject(BranchService);
    private addonSvc     = inject(AddonService);
    private fileSvc      = inject(FileManagerService);
    private toast        = inject(ToastService);

    saving    = signal(false);
    uploading = signal(false);
    categoryOptions = signal<MenuCategoryDto[]>([]);
    branchOptions   = signal<BranchDto[]>([]);
    addonOptions    = signal<AddonDto[]>([]);
    imagePreview    = signal<string | null>(null);

    readonly availabilityOptions = MENU_ITEM_AVAILABILITY_OPTIONS;

    form = this.fb.group({
        categoryId:   [null as number | null, Validators.required],
        name:         ['', Validators.required],
        description:  [''],
        imageUrl:     [null as string | null],
        price:        [0, [Validators.required, Validators.min(0)]],
        costPrice:    [0, [Validators.min(0)]],
        taxPercent:   [0, [Validators.min(0), Validators.max(100)]],
        vatPercent:   [0, [Validators.min(0), Validators.max(100)]],
        availability: ['AVAILABLE'],
        branchId:     [null as number | null],
        isActive:     [true],
        variants:     this.fb.array([]),
        addonIds:     [[] as number[]]
    });

    get variants(): FormArray {
        return this.form.get('variants') as FormArray;
    }

    asGroup(control: any): FormGroup {
        return control as FormGroup;
    }

    ngOnInit(): void {
        this.loadLookups();

        const i = this.item();
        if (i) {
            this.form.patchValue({
                categoryId:   i.categoryId,
                name:         i.name,
                description:  i.description ?? '',
                imageUrl:     i.imageUrl,
                price:        i.price,
                costPrice:    i.costPrice,
                taxPercent:   i.taxPercent,
                vatPercent:   i.vatPercent,
                availability: i.availability,
                branchId:     i.branchId,
                isActive:     i.isActive,
                addonIds:     i.addons
            });
            if (i.imageUrl) this.imagePreview.set(this.resolveImageUrl(i.imageUrl));
            for (const v of i.variants) {
                this.variants.push(this.buildVariantGroup(v));
            }
        }
    }

    private loadLookups(): void {
        this.categorySvc.getAll().subscribe({ next: res => { if (res.success) this.categoryOptions.set(res.data); } });
        this.branchSvc.getAll().subscribe({ next: res => { if (res.success) this.branchOptions.set(res.data); } });
        this.addonSvc.getAll().subscribe({ next: res => { if (res.success) this.addonOptions.set(res.data.filter(a => a.isActive)); } });
    }

    private buildVariantGroup(v?: MenuItemVariantInputDto): FormGroup {
        return this.fb.group({
            name:         [v?.name ?? '', Validators.required],
            price:        [v?.price ?? 0, [Validators.required, Validators.min(0)]],
            isDefault:    [v?.isDefault ?? false],
            displayOrder: [v?.displayOrder ?? this.variants?.length ?? 0]
        });
    }

    addVariant(): void {
        this.variants.push(this.buildVariantGroup({ name: '', price: 0, isDefault: false, displayOrder: this.variants.length }));
    }

    removeVariant(index: number): void {
        this.variants.removeAt(index);
    }

    onImageSelected(event: Event): void {
        const input = event.target as HTMLInputElement;
        const file  = input.files?.[0];
        if (!file) return;
        input.value = '';

        this.uploading.set(true);
        this.fileSvc.upload(file, 'menu-items').subscribe({
            next: res => {
                if (res.success && res.data?.file) {
                    this.form.patchValue({ imageUrl: res.data.file.url });
                    this.imagePreview.set(this.resolveImageUrl(res.data.file.url));
                    this.toast.success('Image uploaded.');
                } else {
                    this.toast.error(res.message ?? 'Upload failed.');
                }
                this.uploading.set(false);
            },
            error: () => { this.toast.error('Image upload failed.'); this.uploading.set(false); }
        });
    }

    private resolveImageUrl(url: string): string {
        return url.startsWith('http') ? url : `${environment.apiBaseUrl.replace('/api', '')}${url}`;
    }

    isInvalid(field: string): boolean {
        const c = this.form.get(field);
        return !!(c?.invalid && (c.dirty || c.touched));
    }

    onSubmit(): void {
        if (this.form.invalid) { this.form.markAllAsTouched(); return; }
        this.saving.set(true);
        const v = this.form.value;
        const i = this.item();

        const dto: CreateMenuItemDto = {
            categoryId:   v.categoryId!,
            name:         v.name!,
            description:  v.description || undefined,
            imageUrl:     v.imageUrl || undefined,
            price:        v.price ?? 0,
            costPrice:    v.costPrice ?? 0,
            taxPercent:   v.taxPercent ?? 0,
            vatPercent:   v.vatPercent ?? 0,
            availability: v.availability as CreateMenuItemDto['availability'],
            branchId:     v.branchId ?? null,
            isActive:     !!v.isActive,
            variants:     (v.variants as MenuItemVariantInputDto[]) ?? [],
            addonIds:     (v.addonIds as number[]) ?? []
        };

        const req = i
            ? this.itemSvc.update(i.id, dto)
            : this.itemSvc.create(dto);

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
