import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TableLazyLoadEvent } from 'primeng/table';
import { ConfirmationService } from 'primeng/api';
import { DialogModule } from 'primeng/dialog';
import { UyteckTable } from '@/app/shared/components/uyteck-table/uyteck-table';
import { ConfirmDialogComponent } from '@/app/shared/components/confirm-dialog/confirm-dialog.component';
import { UyteckColumn, UyteckTableConfig } from '@/app/shared/models/table.models';
import { RecipeService } from '../services/recipe.service';
import { RecipeDto, RecipeFilterDto } from '../models/recipe.models';
import { ToastService } from '@/app/core/services/toast.service';
import { RecipeFormComponent } from '../recipe-form/recipe-form.component';

/** Row shape for the table — adds a client-computed foodCost derived from ingredients. */
type RecipeRow = RecipeDto & { foodCost: number };

@Component({
    selector: 'app-recipe-list',
    standalone: true,
    imports: [
        CommonModule, UyteckTable, ConfirmDialogComponent, DialogModule, RecipeFormComponent
    ],
    providers: [ConfirmationService],
    template: `
        <div class="card p-4">
            <uyteck-table
                [columns]="columns"
                [data]="recipes()"
                [config]="tableConfig()"
                [loading]="loading()"
                menuUrl="/recipes"
                (onLazyLoad)="onLazyLoad($event)"
                (onAddClick)="openForm(null)"
                (onRowEdit)="openForm($event)"
                (onRowDelete)="confirmDelete($event)"
            />
        </div>

        <p-dialog
            [(visible)]="showForm"
            [header]="editingRecipe ? 'Edit Recipe' : 'Add New Recipe'"
            [modal]="true"
            [style]="{width: '640px'}"
            [draggable]="false"
            (onHide)="editingRecipe = null"
        >
            @if (showForm) {
                <app-recipe-form
                    [recipe]="editingRecipe"
                    (saved)="onSaved()"
                    (cancelled)="showForm = false"
                />
            }
        </p-dialog>

        <app-confirm-dialog />
    `
})
export class RecipeListComponent implements OnInit {
    private recipeSvc  = inject(RecipeService);
    private toast      = inject(ToastService);
    private confirmSvc = inject(ConfirmationService);

    recipes = signal<RecipeRow[]>([]);
    loading = signal(true);
    showForm = false;
    editingRecipe: RecipeDto | null = null;

    private currentFilter: RecipeFilterDto = {
        page: 1, pageSize: 10, sortField: 'menuItemName', sortOrder: 1
    };

    readonly columns: UyteckColumn[] = [
        { field: 'menuItemName',           header: 'Menu Item',       sortable: true, minWidth: '160px' },
        { field: 'menuItemPrice',          header: 'Price',           type: 'currency', currencyCode: 'BDT', align: 'right', minWidth: '110px' },
        { field: 'foodCost', header: 'Food Cost', type: 'currency', currencyCode: 'BDT', align: 'right', minWidth: '110px' },
        {
            field: 'preparationTimeMinutes', header: 'Prep Time', minWidth: '100px', align: 'right', hideOnMobile: true,
            formatter: (val) => val ? `${val} min` : '-'
        },
        {
            field: 'isActive', header: 'Status', type: 'badge', minWidth: '100px', align: 'center',
            formatter:     (val) => val ? 'Active' : 'Inactive',
            badgeSeverity: (val) => val ? 'success' : 'secondary'
        }
    ];

    tableConfig = signal<UyteckTableConfig>({
        title:              'Recipes',
        lazy:               true,
        totalRecords:       0,
        rows:               10,
        rowsPerPageOptions: [10, 25, 50],
        sortField:          'menuItemName',
        sortOrder:          1,
        globalFilter:       false,
        addButton:          true,
        addButtonLabel:     'Add Recipe',
        showEditAction:     true,
        showDeleteAction:   true,
        striped:            true
    });

    ngOnInit(): void { this.loadData(); }

    private foodCostOf(recipe: RecipeDto): number {
        return recipe.ingredients.reduce((sum, i) => sum + i.lineCost, 0);
    }

    onLazyLoad(event: TableLazyLoadEvent): void {
        const page     = Math.floor((event.first ?? 0) / (event.rows ?? 10)) + 1;
        const pageSize = event.rows ?? 10;
        this.currentFilter = {
            ...this.currentFilter,
            page,
            pageSize,
            sortField: (event.sortField as string) ?? 'menuItemName',
            sortOrder: event.sortOrder ?? 1
        };
        this.loadData();
    }

    private loadData(): void {
        this.loading.set(true);
        this.recipeSvc.getPaged(this.currentFilter).subscribe({
            next: res => {
                if (res.success) {
                    const rows: RecipeRow[] = res.data.items.map(r => ({ ...r, foodCost: this.foodCostOf(r) }));
                    this.recipes.set(rows);
                    this.tableConfig.update(c => ({ ...c, totalRecords: res.data.totalCount }));
                }
                this.loading.set(false);
            },
            error: () => this.loading.set(false)
        });
    }

    openForm(recipe: RecipeDto | null): void {
        this.editingRecipe = recipe;
        this.showForm       = true;
    }

    onSaved(): void {
        const wasEditing = !!this.editingRecipe;
        this.showForm      = false;
        this.editingRecipe = null;
        this.toast.success(wasEditing ? 'Recipe updated successfully.' : 'Recipe created successfully.');
        this.loadData();
    }

    confirmDelete(recipe: RecipeDto): void {
        this.confirmSvc.confirm({
            message:  `Are you sure you want to delete the recipe for <strong>${recipe.menuItemName}</strong>?`,
            header:   'Confirm Delete',
            icon:     'pi pi-exclamation-triangle',
            acceptLabel: 'Delete',
            rejectLabel: 'Cancel',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => this.deleteRecipe(recipe.id)
        });
    }

    private deleteRecipe(id: number): void {
        this.recipeSvc.delete(id).subscribe({
            next: res => {
                if (res.success) { this.toast.success('Recipe deleted.'); this.loadData(); }
                else this.toast.error(res.message);
            },
            error: () => this.toast.error('Delete failed.')
        });
    }
}
