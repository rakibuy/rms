// ============================================================
// reservation-form.component.ts – Create / Edit reservation
// ============================================================
import { Component, inject, input, output, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { TextareaModule } from 'primeng/textarea';
import { SelectModule } from 'primeng/select';
import { InputNumberModule } from 'primeng/inputnumber';
import { DatePickerModule } from 'primeng/datepicker';
import { ReservationService } from '../services/reservation.service';
import { ReservationDto, CreateReservationDto, RESERVATION_STATUS_OPTIONS } from '../models/reservation.models';
import { BranchService } from '@/app/features/branches/services/branch.service';
import { BranchDto } from '@/app/features/branches/models/branch.models';
import { TableService } from '@/app/features/tables/services/table.service';
import { RestaurantTableDto } from '@/app/features/tables/models/table.models';
import { ToastService } from '@/app/core/services/toast.service';

@Component({
    selector: 'app-reservation-form',
    standalone: true,
    imports: [
        CommonModule, ReactiveFormsModule, ButtonModule, InputTextModule, TextareaModule,
        SelectModule, InputNumberModule, DatePickerModule
    ],
    template: `
        <form [formGroup]="form" (ngSubmit)="onSubmit()" class="flex flex-col gap-4 pt-2">

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                    <label class="block text-sm font-medium mb-1">Customer Name *</label>
                    <input pInputText formControlName="customerName" class="w-full" placeholder="e.g. John Doe" />
                    @if (isInvalid('customerName')) {
                        <small class="text-red-500 text-xs">Customer name is required.</small>
                    }
                </div>
                <div>
                    <label class="block text-sm font-medium mb-1">Phone *</label>
                    <input pInputText formControlName="phone" class="w-full" placeholder="Phone number" />
                    @if (isInvalid('phone')) {
                        <small class="text-red-500 text-xs">Phone is required.</small>
                    }
                </div>
            </div>

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                <div>
                    <label class="block text-sm font-medium mb-1">Date &amp; Time *</label>
                    <p-datepicker
                        formControlName="reservationDateTime"
                        [showTime]="true"
                        hourFormat="12"
                        dateFormat="dd M yy"
                        styleClass="w-full"
                        [showIcon]="true"
                        appendTo="body"
                    />
                    @if (isInvalid('reservationDateTime')) {
                        <small class="text-red-500 text-xs">Date and time are required.</small>
                    }
                </div>
                <div>
                    <label class="block text-sm font-medium mb-1">Guests *</label>
                    <p-inputnumber formControlName="guests" [min]="1" styleClass="w-full" inputStyleClass="w-full" />
                    @if (isInvalid('guests')) {
                        <small class="text-red-500 text-xs">Guests must be greater than 0.</small>
                    }
                </div>
            </div>

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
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
                        (onChange)="onBranchChange()"
                    />
                    @if (isInvalid('branchId')) {
                        <small class="text-red-500 text-xs">Branch is required.</small>
                    }
                </div>
                <div>
                    <label class="block text-sm font-medium mb-1">Table</label>
                    <p-select
                        formControlName="tableId"
                        [options]="tableOptions()"
                        optionLabel="tableNumber"
                        optionValue="id"
                        placeholder="Unassigned"
                        [showClear]="true"
                        [filter]="true"
                        filterBy="tableNumber"
                        styleClass="w-full"
                    />
                </div>
            </div>

            <div>
                <label class="block text-sm font-medium mb-1">Status</label>
                <p-select
                    formControlName="status"
                    [options]="statusOptions"
                    optionLabel="label"
                    optionValue="value"
                    styleClass="w-full sm:w-1/2"
                />
            </div>

            <div>
                <label class="block text-sm font-medium mb-1">Notes</label>
                <textarea pTextarea formControlName="notes" rows="2"
                          class="w-full" placeholder="Special requests, occasion, etc."></textarea>
            </div>

            <div class="flex justify-end gap-2 pt-2 border-t border-surface-200 dark:border-surface-700">
                <p-button label="Cancel" severity="secondary" [outlined]="true"
                          (onClick)="cancelled.emit()" [disabled]="saving()" />
                <p-button type="submit" [label]="reservation() ? 'Update' : 'Create'"
                          icon="pi pi-check" [loading]="saving()" />
            </div>

        </form>
    `
})
export class ReservationFormComponent implements OnInit {
    reservation = input<ReservationDto | null>(null);
    saved       = output<void>();
    cancelled   = output<void>();

    private fb              = inject(FormBuilder);
    private reservationSvc  = inject(ReservationService);
    private branchSvc       = inject(BranchService);
    private tableSvc        = inject(TableService);
    private toast           = inject(ToastService);

    saving = signal(false);
    branchOptions = signal<BranchDto[]>([]);
    tableOptions  = signal<RestaurantTableDto[]>([]);

    readonly statusOptions = RESERVATION_STATUS_OPTIONS;

    form = this.fb.group({
        customerName:        ['', Validators.required],
        phone:                ['', Validators.required],
        reservationDateTime: [null as Date | null, Validators.required],
        guests:               [2, [Validators.required, Validators.min(1)]],
        branchId:             [null as number | null, Validators.required],
        tableId:              [null as number | null],
        status:               ['PENDING'],
        notes:                ['']
    });

    ngOnInit(): void {
        this.loadBranches();

        const r = this.reservation();
        if (r) {
            this.form.patchValue({
                customerName:        r.customerName,
                phone:                r.phone,
                reservationDateTime: new Date(r.reservationDateTime),
                guests:               r.guests,
                branchId:             r.branchId,
                tableId:              r.tableId,
                status:               r.status,
                notes:                r.notes ?? ''
            });
            this.loadTables(r.branchId);
        }
    }

    private loadBranches(): void {
        this.branchSvc.getAll().subscribe({
            next: res => { if (res.success) this.branchOptions.set(res.data); }
        });
    }

    private loadTables(branchId: number): void {
        this.tableSvc.getPaged({ page: 1, pageSize: 200, branchId }).subscribe({
            next: res => { if (res.success) this.tableOptions.set(res.data.items); }
        });
    }

    onBranchChange(): void {
        this.form.patchValue({ tableId: null });
        const branchId = this.form.value.branchId;
        if (branchId) {
            this.loadTables(branchId);
        } else {
            this.tableOptions.set([]);
        }
    }

    isInvalid(field: string): boolean {
        const c = this.form.get(field);
        return !!(c?.invalid && (c.dirty || c.touched));
    }

    onSubmit(): void {
        if (this.form.invalid) { this.form.markAllAsTouched(); return; }
        this.saving.set(true);
        const v = this.form.value;
        const r = this.reservation();

        const dateTime = v.reservationDateTime as Date;

        const dto: CreateReservationDto = {
            customerName:        v.customerName!,
            phone:                v.phone!,
            reservationDateTime: dateTime.toISOString(),
            guests:               v.guests ?? 1,
            notes:                v.notes || undefined,
            status:               v.status as CreateReservationDto['status'],
            tableId:              v.tableId ?? null,
            branchId:             v.branchId!
        };

        const req = r
            ? this.reservationSvc.update(r.id, dto)
            : this.reservationSvc.create(dto);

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
