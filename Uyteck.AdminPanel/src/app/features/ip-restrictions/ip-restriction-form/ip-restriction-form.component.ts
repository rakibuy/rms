// ============================================================
// ip-restriction-form.component.ts – Create / Edit IP restriction rule
// ============================================================
import { Component, inject, input, output, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { TextareaModule } from 'primeng/textarea';
import { SelectModule } from 'primeng/select';
import { CheckboxModule } from 'primeng/checkbox';
import { IpRestrictionService } from '../services/ip-restriction.service';
import { IpRestrictionRuleDto, CreateIpRestrictionRuleDto } from '../models/ip-restriction.models';
import { ToastService } from '@/app/core/services/toast.service';

@Component({
    selector: 'app-ip-restriction-form',
    standalone: true,
    imports: [CommonModule, ReactiveFormsModule, ButtonModule, InputTextModule, TextareaModule, SelectModule, CheckboxModule],
    template: `
        <form [formGroup]="form" (ngSubmit)="onSubmit()" class="flex flex-col gap-4 pt-2">

            <div>
                <label class="block text-sm font-medium mb-1">IP Address or CIDR *</label>
                <input pInputText formControlName="ipAddressOrCidr" class="w-full" placeholder="e.g. 203.0.113.5 or 203.0.113.0/24" />
                @if (isInvalid('ipAddressOrCidr')) {
                    <small class="text-red-500 text-xs">IP address or CIDR block is required.</small>
                }
            </div>

            <div>
                <label class="block text-sm font-medium mb-1">Rule Type *</label>
                <p-select
                    formControlName="isAllowed"
                    [options]="ruleTypeOptions"
                    optionLabel="label"
                    optionValue="value"
                    styleClass="w-full"
                />
                <small class="text-muted-color text-xs">
                    Block rejects the IP. Allow switches the whole system into allow-list mode (only matching IPs pass).
                </small>
            </div>

            <div>
                <label class="block text-sm font-medium mb-1">Description</label>
                <textarea pTextarea formControlName="description" rows="2"
                          class="w-full" placeholder="Why this rule exists"></textarea>
            </div>

            <div class="flex items-center gap-2">
                <p-checkbox formControlName="isActive" binary id="isActive" />
                <label for="isActive" class="text-sm cursor-pointer">Active</label>
            </div>

            <div class="flex justify-end gap-2 pt-2 border-t border-surface-200 dark:border-surface-700">
                <p-button label="Cancel" severity="secondary" [outlined]="true"
                          (onClick)="cancelled.emit()" [disabled]="saving()" />
                <p-button type="submit" [label]="rule() ? 'Update' : 'Create'"
                          icon="pi pi-check" [loading]="saving()" />
            </div>

        </form>
    `
})
export class IpRestrictionFormComponent implements OnInit {
    rule      = input<IpRestrictionRuleDto | null>(null);
    saved     = output<void>();
    cancelled = output<void>();

    private fb      = inject(FormBuilder);
    private ruleSvc = inject(IpRestrictionService);
    private toast   = inject(ToastService);

    saving = signal(false);

    readonly ruleTypeOptions = [
        { label: 'Block', value: false },
        { label: 'Allow', value: true }
    ];

    form = this.fb.group({
        ipAddressOrCidr: ['', Validators.required],
        isAllowed:       [false, Validators.required],
        description:     [''],
        isActive:        [true]
    });

    ngOnInit(): void {
        const r = this.rule();
        if (r) {
            this.form.patchValue({
                ipAddressOrCidr: r.ipAddressOrCidr,
                isAllowed:       r.isAllowed,
                description:     r.description ?? '',
                isActive:        r.isActive
            });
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
        const r = this.rule();

        const dto: CreateIpRestrictionRuleDto = {
            ipAddressOrCidr: v.ipAddressOrCidr!,
            isAllowed:       !!v.isAllowed,
            description:     v.description || undefined,
            isActive:        !!v.isActive
        };

        const req = r
            ? this.ruleSvc.update(r.id, dto)
            : this.ruleSvc.create(dto);

        req.subscribe({
            next: res => {
                if (res.success) this.saved.emit();
                else this.toast.error(res.message);
                this.saving.set(false);
            },
            error: (err) => {
                this.toast.error(err?.error?.message || 'Operation failed.');
                this.saving.set(false);
            }
        });
    }
}
