// ============================================================
// delivery-detail.component.ts – assign delivery person + advance status + proof-of-delivery upload
// ============================================================
import { Component, inject, input, output, signal, computed, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { SelectModule } from 'primeng/select';
import { TextareaModule } from 'primeng/textarea';
import { TagModule } from 'primeng/tag';
import { DeliveryService } from '../services/delivery.service';
import { DeliveryDto, DeliveryStatus } from '../models/delivery.models';
import { DeliveryStaffService } from '@/app/features/delivery-staff/services/delivery-staff.service';
import { DeliveryPersonDto } from '@/app/features/delivery-staff/models/delivery-staff.models';
import { FileManagerService } from '@/app/features/file-manager/services/file.service';
import { environment } from '@/environments/environment';
import { ToastService } from '@/app/core/services/toast.service';

@Component({
    selector: 'app-delivery-detail',
    standalone: true,
    imports: [CommonModule, FormsModule, ButtonModule, SelectModule, TextareaModule, TagModule],
    template: `
        <div class="flex flex-col gap-4 pt-2">

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-3 text-sm">
                <div><span class="text-muted-color">Order:</span> <span class="font-medium">{{ delivery().orderNumber }}</span></div>
                <div><span class="text-muted-color">Status:</span> <p-tag [value]="statusLabel()" [severity]="statusSeverity()" /></div>
                <div class="sm:col-span-2"><span class="text-muted-color">Address:</span> {{ delivery().deliveryAddress }}</div>
                <div><span class="text-muted-color">Charge:</span> {{ delivery().deliveryCharge | number: '1.2-2' }}</div>
                <div><span class="text-muted-color">Delivery Person:</span> {{ delivery().deliveryPersonName ?? 'Unassigned' }}</div>
                <div class="sm:col-span-2">
                    <span class="text-muted-color">Last Known Location:</span>
                    @if (delivery().latitude !== null && delivery().longitude !== null) {
                        {{ delivery().latitude }}, {{ delivery().longitude }}
                        <span class="text-muted-color text-xs">(updated {{ delivery().lastLocationUpdatedAt | date: 'short' }})</span>
                    } @else {
                        <span class="text-muted-color">No location reported yet</span>
                    }
                </div>
                @if (delivery().status === 'FAILED' && delivery().failureReason) {
                    <div class="sm:col-span-2 text-red-500"><span class="text-muted-color">Failure Reason:</span> {{ delivery().failureReason }}</div>
                }
                @if (delivery().proofOfDeliveryImageUrl) {
                    <div class="sm:col-span-2">
                        <span class="text-muted-color block mb-1">Proof of Delivery:</span>
                        <img [src]="resolveImageUrl(delivery().proofOfDeliveryImageUrl!)" alt="Proof of delivery"
                             class="w-32 h-32 object-cover rounded-md border border-surface-200 dark:border-surface-700" />
                    </div>
                }
            </div>

            @if (delivery().status === 'PENDING' || delivery().status === 'ASSIGNED') {
                <div class="border-t border-surface-200 dark:border-surface-700 pt-3">
                    <label class="block text-sm font-medium mb-1">Assign Delivery Person</label>
                    <div class="flex gap-2">
                        <p-select
                            [(ngModel)]="selectedDeliveryPersonId"
                            [options]="availablePersons()"
                            optionLabel="name"
                            optionValue="id"
                            placeholder="Select an available delivery person"
                            [filter]="true"
                            filterBy="name"
                            styleClass="w-full"
                        />
                        <p-button label="Assign" icon="pi pi-user-plus" [loading]="working()"
                                  [disabled]="!selectedDeliveryPersonId" (onClick)="assign()" />
                    </div>
                    @if (availablePersons().length === 0) {
                        <small class="text-muted-color text-xs">No available delivery persons for this branch right now.</small>
                    }
                </div>
            }

            @if (delivery().status === 'ASSIGNED' || delivery().status === 'PICKED_UP' || delivery().status === 'ON_THE_WAY') {
                <div class="border-t border-surface-200 dark:border-surface-700 pt-3">
                    <label class="block text-sm font-medium mb-2">Advance Status</label>
                    <div class="flex flex-wrap gap-2">
                        @if (delivery().status === 'ASSIGNED') {
                            <p-button label="Picked Up" icon="pi pi-box" size="small" [loading]="working()" (onClick)="markPickedUp()" />
                        }
                        @if (delivery().status === 'PICKED_UP') {
                            <p-button label="On the Way" icon="pi pi-directions" size="small" [loading]="working()" (onClick)="markOnTheWay()" />
                        }
                        @if (delivery().status === 'ON_THE_WAY') {
                            <p-button label="Mark Delivered" icon="pi pi-check-circle" size="small" severity="success"
                                      [loading]="working()" (onClick)="showDeliverForm.set(true)" />
                            <p-button label="Mark Failed" icon="pi pi-times-circle" size="small" severity="danger"
                                      [outlined]="true" [loading]="working()" (onClick)="showFailForm.set(true)" />
                        }
                    </div>
                </div>
            }

            @if (showDeliverForm()) {
                <div class="border-t border-surface-200 dark:border-surface-700 pt-3 flex flex-col gap-3">
                    <label class="block text-sm font-medium">Proof of Delivery</label>
                    <div class="flex items-center gap-3">
                        @if (proofImagePreview()) {
                            <img [src]="proofImagePreview()" alt="Preview"
                                 class="w-16 h-16 object-cover rounded-md border border-surface-200 dark:border-surface-700" />
                        }
                        <p-button type="button" label="Upload Photo" icon="pi pi-upload" size="small"
                                  [outlined]="true" [loading]="uploading()" (onClick)="fileInput.click()" />
                        <input #fileInput type="file" class="hidden" accept="image/*" (change)="onImageSelected($event)" />
                    </div>
                    <textarea pTextarea [(ngModel)]="deliveryNotes" rows="2" class="w-full" placeholder="Delivery notes (optional)"></textarea>
                    <div class="flex justify-end gap-2">
                        <p-button label="Cancel" severity="secondary" [outlined]="true" (onClick)="showDeliverForm.set(false)" [disabled]="working()" />
                        <p-button label="Confirm Delivered" icon="pi pi-check" severity="success" [loading]="working()" (onClick)="markDelivered()" />
                    </div>
                </div>
            }

            @if (showFailForm()) {
                <div class="border-t border-surface-200 dark:border-surface-700 pt-3 flex flex-col gap-3">
                    <label class="block text-sm font-medium">Failure Reason *</label>
                    <textarea pTextarea [(ngModel)]="failureReason" rows="2" class="w-full" placeholder="Why did the delivery fail?"></textarea>
                    <div class="flex justify-end gap-2">
                        <p-button label="Cancel" severity="secondary" [outlined]="true" (onClick)="showFailForm.set(false)" [disabled]="working()" />
                        <p-button label="Confirm Failed" icon="pi pi-times" severity="danger" [loading]="working()"
                                  [disabled]="!failureReason" (onClick)="markFailed()" />
                    </div>
                </div>
            }
        </div>
    `
})
export class DeliveryDetailComponent implements OnInit {
    delivery = input.required<DeliveryDto>();
    updated  = output<void>();

    private deliverySvc      = inject(DeliveryService);
    private deliveryStaffSvc = inject(DeliveryStaffService);
    private fileSvc          = inject(FileManagerService);
    private toast            = inject(ToastService);

    working  = signal(false);
    uploading = signal(false);
    availablePersons = signal<DeliveryPersonDto[]>([]);
    selectedDeliveryPersonId: number | null = null;

    showDeliverForm = signal(false);
    showFailForm    = signal(false);
    proofImageUrl: string | null = null;
    proofImagePreview = signal<string | null>(null);
    deliveryNotes = '';
    failureReason = '';

    private static readonly STATUS_SEVERITY: Record<DeliveryStatus, 'success' | 'info' | 'warn' | 'danger' | 'secondary'> = {
        PENDING:    'secondary',
        ASSIGNED:   'info',
        PICKED_UP:  'info',
        ON_THE_WAY: 'warn',
        DELIVERED:  'success',
        FAILED:     'danger'
    };

    statusLabel = computed(() => this.delivery().status.replace(/_/g, ' '));
    statusSeverity = computed(() => DeliveryDetailComponent.STATUS_SEVERITY[this.delivery().status]);

    ngOnInit(): void {
        if (this.delivery().status === 'PENDING' || this.delivery().status === 'ASSIGNED') {
            this.loadAvailablePersons();
        }
    }

    private loadAvailablePersons(): void {
        // Branch isn't directly on DeliveryDto — resolved server-side via the order's branch on assign;
        // for the picker we load all currently-available persons across branches (kept simple per spec).
        this.deliveryStaffSvc.getPaged({ page: 1, pageSize: 100, sortField: 'name', sortOrder: 1 }).subscribe({
            next: res => {
                if (res.success) {
                    this.availablePersons.set(res.data.items.filter(p => p.currentStatus === 'AVAILABLE' && p.isActive));
                }
            }
        });
    }

    resolveImageUrl(url: string): string {
        return url.startsWith('http') ? url : `${environment.apiBaseUrl.replace('/api', '')}${url}`;
    }

    assign(): void {
        if (!this.selectedDeliveryPersonId) return;
        this.working.set(true);
        this.deliverySvc.assign(this.delivery().id, { deliveryPersonId: this.selectedDeliveryPersonId }).subscribe({
            next: res => {
                if (res.success) { this.toast.success('Delivery person assigned.'); this.updated.emit(); }
                else this.toast.error(res.message);
                this.working.set(false);
            },
            error: () => { this.toast.error('Assignment failed.'); this.working.set(false); }
        });
    }

    markPickedUp(): void {
        this.working.set(true);
        this.deliverySvc.markPickedUp(this.delivery().id).subscribe({
            next: res => {
                if (res.success) { this.toast.success('Marked as picked up.'); this.updated.emit(); }
                else this.toast.error(res.message);
                this.working.set(false);
            },
            error: () => { this.toast.error('Update failed.'); this.working.set(false); }
        });
    }

    markOnTheWay(): void {
        this.working.set(true);
        this.deliverySvc.markOnTheWay(this.delivery().id).subscribe({
            next: res => {
                if (res.success) { this.toast.success('Marked as on the way.'); this.updated.emit(); }
                else this.toast.error(res.message);
                this.working.set(false);
            },
            error: () => { this.toast.error('Update failed.'); this.working.set(false); }
        });
    }

    onImageSelected(event: Event): void {
        const input = event.target as HTMLInputElement;
        const file  = input.files?.[0];
        if (!file) return;
        input.value = '';

        this.uploading.set(true);
        this.fileSvc.upload(file, 'proof-of-delivery').subscribe({
            next: res => {
                if (res.success && res.data?.file) {
                    this.proofImageUrl = res.data.file.url;
                    this.proofImagePreview.set(this.resolveImageUrl(res.data.file.url));
                    this.toast.success('Image uploaded.');
                } else {
                    this.toast.error(res.message ?? 'Upload failed.');
                }
                this.uploading.set(false);
            },
            error: () => { this.toast.error('Image upload failed.'); this.uploading.set(false); }
        });
    }

    markDelivered(): void {
        this.working.set(true);
        this.deliverySvc.markDelivered(this.delivery().id, {
            proofOfDeliveryImageUrl: this.proofImageUrl ?? undefined,
            proofOfDeliveryNotes: this.deliveryNotes || undefined
        }).subscribe({
            next: res => {
                if (res.success) { this.toast.success('Delivery marked as delivered.'); this.showDeliverForm.set(false); this.updated.emit(); }
                else this.toast.error(res.message);
                this.working.set(false);
            },
            error: () => { this.toast.error('Update failed.'); this.working.set(false); }
        });
    }

    markFailed(): void {
        if (!this.failureReason) return;
        this.working.set(true);
        this.deliverySvc.markFailed(this.delivery().id, { failureReason: this.failureReason }).subscribe({
            next: res => {
                if (res.success) { this.toast.success('Delivery marked as failed.'); this.showFailForm.set(false); this.updated.emit(); }
                else this.toast.error(res.message);
                this.working.set(false);
            },
            error: () => { this.toast.error('Update failed.'); this.working.set(false); }
        });
    }
}
