// ============================================================
// restaurant-profile.component.ts
// Standalone settings form for restaurant-wide profile info.
// Reuses the generic AppSetting infra (Category = "Restaurant") —
// no dedicated Restaurant entity/table. Each form field maps to
// one AppSetting row keyed "Restaurant:<Field>".
// ============================================================
import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { TextareaModule } from 'primeng/textarea';
import { SkeletonModule } from 'primeng/skeleton';
import { forkJoin } from 'rxjs';
import { RestaurantProfileService, RESTAURANT_CATEGORY } from './services/restaurant-profile.service';
import { AppSettingDto } from './models/restaurant-profile.models';
import { ToastService } from '@/app/core/services/toast.service';

/** Maps form control names to the AppSetting key suffix (Restaurant:<suffix>). */
const FIELD_KEYS: Record<string, string> = {
    name:         'Name',
    logo:         'Logo',
    address:      'Address',
    phone:        'Phone',
    email:        'Email',
    website:      'Website',
    taxNumber:    'TaxNumber',
    bin:          'BIN',
    vat:          'VAT',
    currency:     'Currency',
    timeZone:     'TimeZone',
    openingHours: 'OpeningHours'
};

@Component({
    selector: 'app-restaurant-profile',
    standalone: true,
    imports: [CommonModule, ReactiveFormsModule, ButtonModule, InputTextModule, TextareaModule, SkeletonModule],
    template: `
        <div class="card p-4 md:p-6 max-w-4xl">
            <div class="mb-5">
                <h2 class="text-xl font-semibold text-surface-900 dark:text-surface-0 flex items-center gap-2">
                    <i class="pi pi-building text-primary"></i> Restaurant Profile
                </h2>
                <p class="text-sm text-muted-color mt-1">
                    Core restaurant information used across the platform (receipts, reports, branding).
                </p>
            </div>

            @if (loading()) {
                <div class="flex flex-col gap-3">
                    @for (i of [1,2,3,4,5,6]; track i) {
                        <p-skeleton height="2.5rem" />
                    }
                </div>
            } @else {
                <form [formGroup]="form" (ngSubmit)="onSubmit()" class="flex flex-col gap-4">

                    <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                        <div>
                            <label class="block text-sm font-medium mb-1">Restaurant Name *</label>
                            <input pInputText formControlName="name" class="w-full" placeholder="e.g. Uyteck Kitchen" />
                            @if (isInvalid('name')) {
                                <small class="text-red-500 text-xs">Restaurant name is required.</small>
                            }
                        </div>
                        <div>
                            <label class="block text-sm font-medium mb-1">Logo URL</label>
                            <input pInputText formControlName="logo" class="w-full" placeholder="https://..." />
                        </div>
                    </div>

                    <div>
                        <label class="block text-sm font-medium mb-1">Address</label>
                        <textarea pTextarea formControlName="address" rows="2" class="w-full" placeholder="Restaurant address"></textarea>
                    </div>

                    <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
                        <div>
                            <label class="block text-sm font-medium mb-1">Phone</label>
                            <input pInputText formControlName="phone" class="w-full" placeholder="Phone number" />
                        </div>
                        <div>
                            <label class="block text-sm font-medium mb-1">Email</label>
                            <input pInputText formControlName="email" type="email" class="w-full" placeholder="Contact email" />
                            @if (isInvalid('email')) {
                                <small class="text-red-500 text-xs">Valid email required.</small>
                            }
                        </div>
                    </div>

                    <div>
                        <label class="block text-sm font-medium mb-1">Website</label>
                        <input pInputText formControlName="website" class="w-full" placeholder="https://..." />
                    </div>

                    <div class="grid grid-cols-1 sm:grid-cols-3 gap-4">
                        <div>
                            <label class="block text-sm font-medium mb-1">Tax Number</label>
                            <input pInputText formControlName="taxNumber" class="w-full" />
                        </div>
                        <div>
                            <label class="block text-sm font-medium mb-1">BIN</label>
                            <input pInputText formControlName="bin" class="w-full" />
                        </div>
                        <div>
                            <label class="block text-sm font-medium mb-1">VAT</label>
                            <input pInputText formControlName="vat" class="w-full" />
                        </div>
                    </div>

                    <div class="grid grid-cols-1 sm:grid-cols-3 gap-4">
                        <div>
                            <label class="block text-sm font-medium mb-1">Currency</label>
                            <input pInputText formControlName="currency" class="w-full" placeholder="e.g. BDT" />
                        </div>
                        <div>
                            <label class="block text-sm font-medium mb-1">Time Zone</label>
                            <input pInputText formControlName="timeZone" class="w-full" placeholder="e.g. Asia/Dhaka" />
                        </div>
                        <div>
                            <label class="block text-sm font-medium mb-1">Opening Hours</label>
                            <input pInputText formControlName="openingHours" class="w-full" placeholder="e.g. 10:00-22:00" />
                        </div>
                    </div>

                    <div class="flex justify-end gap-2 pt-3 border-t border-surface-200 dark:border-surface-700">
                        <p-button type="submit" label="Save Changes" icon="pi pi-check" [loading]="saving()" />
                    </div>

                </form>
            }
        </div>
    `
})
export class RestaurantProfileComponent implements OnInit {
    private fb      = inject(FormBuilder);
    private svc     = inject(RestaurantProfileService);
    private toast   = inject(ToastService);

    loading = signal(true);
    saving  = signal(false);

    form = this.fb.group({
        name:         ['', Validators.required],
        logo:         [''],
        address:      [''],
        phone:        [''],
        email:        ['', Validators.email],
        website:      [''],
        taxNumber:    [''],
        bin:          [''],
        vat:          [''],
        currency:     ['BDT'],
        timeZone:     ['Asia/Dhaka'],
        openingHours: ['']
    });

    ngOnInit(): void {
        this.load();
    }

    isInvalid(field: string): boolean {
        const c = this.form.get(field);
        return !!(c?.invalid && (c.dirty || c.touched));
    }

    private load(): void {
        this.loading.set(true);
        this.svc.getList({ category: RESTAURANT_CATEGORY, page: 1, pageSize: 100 }).subscribe({
            next: res => {
                if (res.success) {
                    const byKey = new Map<string, AppSettingDto>();
                    for (const item of res.data.items) byKey.set(item.settingKey, item);

                    const patch: Record<string, string> = {};
                    for (const [field, suffix] of Object.entries(FIELD_KEYS)) {
                        const setting = byKey.get(`Restaurant:${suffix}`);
                        if (setting?.settingValue !== undefined && setting.settingValue !== null) {
                            patch[field] = setting.settingValue;
                        }
                    }
                    this.form.patchValue(patch);
                }
                this.loading.set(false);
            },
            error: () => this.loading.set(false)
        });
    }

    onSubmit(): void {
        if (this.form.invalid) { this.form.markAllAsTouched(); return; }
        this.saving.set(true);

        const v = this.form.value;
        const requests = Object.entries(FIELD_KEYS).map(([field, suffix]) =>
            this.svc.upsert({
                settingKey:   `Restaurant:${suffix}`,
                settingValue: (v as Record<string, string>)[field] ?? '',
                category:     RESTAURANT_CATEGORY,
                isEncrypted:  false,
                isReadonly:   false
            })
        );

        forkJoin(requests).subscribe({
            next: results => {
                this.saving.set(false);
                if (results.every(r => r.success)) {
                    this.toast.success('Restaurant profile updated successfully.');
                } else {
                    this.toast.error('Some settings failed to save.');
                }
            },
            error: () => {
                this.saving.set(false);
                this.toast.error('Failed to save restaurant profile.');
            }
        });
    }
}
