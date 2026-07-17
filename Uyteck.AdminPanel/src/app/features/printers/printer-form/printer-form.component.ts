// ============================================================
// printer-form.component.ts – Create / Edit printer configuration
// ============================================================
import { Component, inject, input, output, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { SelectModule } from 'primeng/select';
import { CheckboxModule } from 'primeng/checkbox';
import { PrinterService } from '../services/printer.service';
import { PrinterDto, CreatePrinterDto, PRINTER_TYPE_OPTIONS } from '../models/printer.models';
import { BranchService } from '@/app/features/branches/services/branch.service';
import { BranchDto } from '@/app/features/branches/models/branch.models';
import { ToastService } from '@/app/core/services/toast.service';

@Component({
    selector: 'app-printer-form',
    standalone: true,
    imports: [CommonModule, ReactiveFormsModule, ButtonModule, InputTextModule, SelectModule, CheckboxModule],
    template: `
        <form [formGroup]="form" (ngSubmit)="onSubmit()" class="flex flex-col gap-4 pt-2">

            <div>
                <label class="block text-sm font-medium mb-1">Name *</label>
                <input pInputText formControlName="name" class="w-full" placeholder="e.g. Kitchen Printer 1" />
                @if (isInvalid('name')) {
                    <small class="text-red-500 text-xs">Name is required.</small>
                }
            </div>

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                    <label class="block text-sm font-medium mb-1">Printer Type *</label>
                    <p-select
                        formControlName="printerType"
                        [options]="printerTypeOptions"
                        optionLabel="label"
                        optionValue="value"
                        placeholder="Select printer type"
                        styleClass="w-full"
                    />
                    @if (isInvalid('printerType')) {
                        <small class="text-red-500 text-xs">Printer type is required.</small>
                    }
                </div>
                <div>
                    <label class="block text-sm font-medium mb-1">Branch *</label>
                    <p-select
                        formControlName="branchId"
                        [options]="branchOptions()"
                        optionLabel="name"
                        optionValue="id"
                        placeholder="Select a branch"
                        [filter]="true"
                        filterBy="name"
                        styleClass="w-full"
                    />
                    @if (isInvalid('branchId')) {
                        <small class="text-red-500 text-xs">Branch is required.</small>
                    }
                </div>
            </div>

            <div>
                <label class="block text-sm font-medium mb-1">Connection Info</label>
                <input pInputText formControlName="connectionInfo" class="w-full" placeholder="e.g. 192.168.1.50:9100 or device identifier" />
                <small class="text-muted-color text-xs">Free text — an IP:port for network printers or a device identifier for Bluetooth. Not connected to or validated in this build.</small>
            </div>

            <div class="flex items-center gap-4">
                <div class="flex items-center gap-2">
                    <p-checkbox formControlName="isDefault" binary id="isDefault" />
                    <label for="isDefault" class="text-sm cursor-pointer">Default for this branch + type</label>
                </div>
                <div class="flex items-center gap-2">
                    <p-checkbox formControlName="isActive" binary id="isActive" />
                    <label for="isActive" class="text-sm cursor-pointer">Active</label>
                </div>
            </div>

            <div class="flex justify-end gap-2 pt-2 border-t border-surface-200 dark:border-surface-700">
                <p-button label="Cancel" severity="secondary" [outlined]="true"
                          (onClick)="cancelled.emit()" [disabled]="saving()" />
                <p-button type="submit" [label]="printer() ? 'Update' : 'Create'"
                          icon="pi pi-check" [loading]="saving()" />
            </div>

        </form>
    `
})
export class PrinterFormComponent implements OnInit {
    printer   = input<PrinterDto | null>(null);
    saved     = output<void>();
    cancelled = output<void>();

    private fb          = inject(FormBuilder);
    private printerSvc  = inject(PrinterService);
    private branchSvc   = inject(BranchService);
    private toast       = inject(ToastService);

    saving = signal(false);
    branchOptions = signal<BranchDto[]>([]);
    printerTypeOptions = PRINTER_TYPE_OPTIONS;

    form = this.fb.group({
        name:           ['', Validators.required],
        printerType:    [null as string | null, Validators.required],
        connectionInfo: [''],
        branchId:       [null as number | null, Validators.required],
        isDefault:      [false],
        isActive:       [true]
    });

    ngOnInit(): void {
        this.loadBranches();

        const p = this.printer();
        if (p) {
            this.form.patchValue({
                name:           p.name,
                printerType:    p.printerType,
                connectionInfo: p.connectionInfo ?? '',
                branchId:       p.branchId,
                isDefault:      p.isDefault,
                isActive:       p.isActive
            });
        }
    }

    private loadBranches(): void {
        this.branchSvc.getAll().subscribe({ next: res => { if (res.success) this.branchOptions.set(res.data); } });
    }

    isInvalid(field: string): boolean {
        const c = this.form.get(field);
        return !!(c?.invalid && (c.dirty || c.touched));
    }

    onSubmit(): void {
        if (this.form.invalid) { this.form.markAllAsTouched(); return; }
        this.saving.set(true);
        const v = this.form.value;
        const p = this.printer();

        const dto: CreatePrinterDto = {
            name:           v.name!,
            printerType:    v.printerType!,
            connectionInfo: v.connectionInfo || undefined,
            branchId:       v.branchId!,
            isDefault:      !!v.isDefault,
            isActive:       !!v.isActive
        };

        const req = p
            ? this.printerSvc.update(p.id, dto)
            : this.printerSvc.create(dto);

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
