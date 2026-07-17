import { Component, inject, signal, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule, ReactiveFormsModule, FormBuilder, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { TextareaModule } from 'primeng/textarea';
import { MessageModule } from 'primeng/message';
import { DividerModule } from 'primeng/divider';
import { TagModule } from 'primeng/tag';
import { ChipModule } from 'primeng/chip';
import { ToastService } from '@/app/core/services/toast.service';
import { WhatsAppService } from './services/whatsapp.service';
import { WhatsAppSendResult, WhatsAppStatusDto } from './models/whatsapp.models';

@Component({
    selector: 'app-whatsapp',
    standalone: true,
    imports: [
        CommonModule, FormsModule, ReactiveFormsModule,
        ButtonModule, InputTextModule, TextareaModule,
        MessageModule, DividerModule, TagModule, ChipModule
    ],
    template: `
    <div class="flex flex-col gap-6" style="max-width: 860px; margin: 0 auto;">

        <!-- ── Header ── -->
        <div class="card p-5">
            <div class="flex items-center gap-4">
                <div class="wa-icon-wrap">
                    <svg viewBox="0 0 24 24" width="32" height="32" fill="#25D366">
                        <path d="M17.472 14.382c-.297-.149-1.758-.867-2.03-.967-.273-.099-.471-.148-.67.15-.197.297-.767.966-.94 1.164-.173.199-.347.223-.644.075-.297-.15-1.255-.463-2.39-1.475-.883-.788-1.48-1.761-1.653-2.059-.173-.297-.018-.458.13-.606.134-.133.298-.347.446-.52.149-.174.198-.298.298-.497.099-.198.05-.371-.025-.52-.075-.149-.669-1.612-.916-2.207-.242-.579-.487-.5-.669-.51-.173-.008-.371-.01-.57-.01-.198 0-.52.074-.792.372-.272.297-1.04 1.016-1.04 2.479 0 1.462 1.065 2.875 1.213 3.074.149.198 2.096 3.2 5.077 4.487.709.306 1.262.489 1.694.625.712.227 1.36.195 1.871.118.571-.085 1.758-.719 2.006-1.413.248-.694.248-1.289.173-1.413-.074-.124-.272-.198-.57-.347z"/>
                        <path d="M12 0C5.373 0 0 5.373 0 12c0 2.127.558 4.122 1.532 5.857L.057 23.928l6.264-1.643A11.94 11.94 0 0012 24c6.627 0 12-5.373 12-12S18.627 0 12 0zm0 21.818a9.818 9.818 0 01-5.007-1.372l-.36-.213-3.719.976.992-3.625-.235-.372A9.818 9.818 0 1112 21.818z"/>
                    </svg>
                </div>
                <div>
                    <h2 class="text-xl font-bold m-0">WhatsApp Messaging</h2>
                    <p class="text-muted-color text-sm m-0 mt-1">Green API — Free (1500 messages/month)</p>
                </div>
                <div class="ml-auto">
                    @if (statusLoading()) {
                        <span class="text-sm text-muted-color"><i class="pi pi-spin pi-spinner mr-1"></i>Checking...</span>
                    } @else if (status()) {
                        @if (status()!.isConnected) {
                            <p-tag value="Connected" severity="success" icon="pi pi-check-circle" />
                        } @else {
                            <p-tag [value]="status()!.stateInstance" severity="warn" icon="pi pi-exclamation-triangle" />
                        }
                    }
                    <p-button icon="pi pi-refresh" [rounded]="true" [text]="true" size="small"
                              class="ml-2" [loading]="statusLoading()" (onClick)="loadStatus()" />
                </div>
            </div>
        </div>

        <!-- ── Setup Guide ── -->
        @if (!status()?.isConnected && !statusLoading()) {
        <div class="card p-5">
            <div class="section-title"><i class="pi pi-info-circle"></i> Setup — 5 minutes, completely free</div>
            <ol class="setup-list">
                <li>
                    <strong>green-api.com</strong> এ register করুন (কোনো credit card লাগবে না)
                    <br><small class="text-muted-color">Developer plan: 1500 message/month সম্পূর্ণ বিনামূল্যে</small>
                </li>
                <li>
                    Dashboard থেকে একটি <strong>Instance</strong> তৈরি করুন
                    <br><small class="text-muted-color">আপনি <code>idInstance</code> ও <code>apiTokenInstance</code> পাবেন</small>
                </li>
                <li>
                    Instance-এর QR code স্ক্যান করুন আপনার <strong>WhatsApp</strong> দিয়ে
                    <br><small class="text-muted-color">WhatsApp → Settings → Linked Devices → Link a Device</small>
                </li>
                <li>
                    <code>appsettings.json</code>-এ এই দুটি value বসান:
                    <div class="code-block mt-2">
<pre>"GreenApi": &#123;
  "IdInstance": "YOUR_INSTANCE_ID",
  "ApiToken":   "YOUR_API_TOKEN"
&#125;</pre>
                    </div>
                </li>
                <li>Backend restart করুন — উপরে <strong>Connected</strong> দেখালে সব ঠিক আছে!</li>
            </ol>
        </div>
        }

        <!-- ── Send Single Message ── -->
        <div class="card p-5">
            <div class="section-title"><i class="pi pi-send"></i> Single Message পাঠান</div>

            <form [formGroup]="singleForm" (ngSubmit)="sendSingle()">
                <div class="flex flex-col gap-4">

                    <div class="field">
                        <label class="field-label">Phone Number (country code সহ)</label>
                        <input pInputText formControlName="phoneNumber"
                               placeholder="8801712345678" class="w-full"
                               [class.ng-invalid]="singleForm.get('phoneNumber')?.touched && singleForm.get('phoneNumber')?.invalid" />
                        <small class="text-muted-color">
                            Bangladesh: <code>8801XXXXXXXXX</code> &nbsp;|&nbsp;
                            India: <code>91XXXXXXXXXX</code> &nbsp;|&nbsp;
                            US: <code>1XXXXXXXXXX</code>
                        </small>
                    </div>

                    <div class="field">
                        <label class="field-label">Message</label>
                        <textarea pTextarea formControlName="message" rows="4"
                                  placeholder="আপনার message লিখুন..."
                                  class="w-full" style="resize:vertical"></textarea>
                        <small class="text-right text-muted-color block">
                            {{ singleForm.get('message')?.value?.length ?? 0 }} / 4000
                        </small>
                    </div>

                    @if (singleError()) {
                        <p-message severity="error" [text]="singleError()!" styleClass="w-full" />
                    }
                    @if (singleSuccess()) {
                        <p-message severity="success" [text]="singleSuccess()!" styleClass="w-full" />
                    }

                    <div class="flex justify-end">
                        <p-button type="submit" label="WhatsApp পাঠান" icon="pi pi-send"
                                  [loading]="singleLoading()"
                                  [disabled]="singleForm.invalid || singleLoading()" />
                    </div>
                </div>
            </form>
        </div>

        <p-divider align="center"><span class="text-muted-color text-sm">অথবা</span></p-divider>

        <!-- ── Send Bulk Message ── -->
        <div class="card p-5">
            <div class="section-title"><i class="pi pi-users"></i> Bulk Message (একসাথে অনেকজনকে)</div>

            <div class="flex flex-col gap-4">

                <div class="field">
                    <label class="field-label">Phone Numbers যোগ করুন</label>
                    <div class="flex gap-2">
                        <input pInputText [(ngModel)]="bulkPhoneInput"
                               placeholder="8801712345678"
                               class="flex-1"
                               (keyup.enter)="addBulkPhone()" />
                        <p-button label="Add" icon="pi pi-plus" severity="secondary"
                                  [outlined]="true" (onClick)="addBulkPhone()" />
                    </div>
                    <small class="text-muted-color">Enter বা Add বাটন দিয়ে list-এ যোগ করুন। Max 50টি।</small>
                </div>

                @if (bulkPhones().length > 0) {
                    <div class="phone-chip-list">
                        @for (phone of bulkPhones(); track phone) {
                            <div class="phone-chip">
                                <i class="pi pi-whatsapp text-green-500"></i>
                                {{ phone }}
                                <button class="chip-remove" (click)="removePhone(phone)" type="button">×</button>
                            </div>
                        }
                    </div>
                    <div class="text-sm text-muted-color">{{ bulkPhones().length }} নম্বর যোগ করা হয়েছে</div>
                }

                <div class="field">
                    <label class="field-label">Message</label>
                    <textarea pTextarea [(ngModel)]="bulkMessage" rows="4"
                              placeholder="সবার কাছে একই message যাবে..."
                              class="w-full" style="resize:vertical"></textarea>
                </div>

                @if (bulkResults().length > 0) {
                    <div class="results-table">
                        <div class="results-header">
                            <span>Phone</span>
                            <span>Status</span>
                            <span>Message ID</span>
                        </div>
                        @for (r of bulkResults(); track r.phoneNumber) {
                            <div class="results-row">
                                <span>{{ r.phoneNumber }}</span>
                                <p-tag [value]="r.success ? 'Sent' : 'Failed'"
                                       [severity]="r.success ? 'success' : 'danger'" />
                                <span class="text-xs text-muted-color">{{ r.messageId || r.error || '—' }}</span>
                            </div>
                        }
                    </div>
                }

                <div class="flex justify-end">
                    <p-button label="সবাইকে পাঠান ({{ bulkPhones().length }})"
                              icon="pi pi-send"
                              [loading]="bulkLoading()"
                              [disabled]="bulkPhones().length === 0 || !bulkMessage.trim() || bulkLoading()"
                              (onClick)="sendBulk()" />
                </div>
            </div>
        </div>

    </div>
    `,
    styles: [`
        .card { background: var(--surface-card); border-radius: 12px; padding: 1.25rem; box-shadow: 0 1px 6px rgba(0,0,0,.06); }

        .wa-icon-wrap { width: 52px; height: 52px; border-radius: 12px; background: #e7fbe9; display: flex; align-items: center; justify-content: center; flex-shrink: 0; }

        .section-title { font-size: .7rem; font-weight: 700; text-transform: uppercase; letter-spacing: .07em; color: var(--text-color-secondary); display: flex; align-items: center; gap: .4rem; margin-bottom: 1rem; }

        .field { display: flex; flex-direction: column; gap: .35rem; }
        .field-label { font-size: .7rem; font-weight: 600; text-transform: uppercase; letter-spacing: .04em; color: var(--text-color-secondary); }

        .setup-list { padding-left: 1.5rem; display: flex; flex-direction: column; gap: .85rem; font-size: .875rem; color: var(--text-color); }
        .setup-list li { line-height: 1.6; }
        .code-block { background: var(--surface-ground); border: 1px solid var(--surface-border); border-radius: 8px; padding: .75rem 1rem; }
        .code-block pre { margin: 0; font-size: .8rem; color: var(--text-color); font-family: monospace; }
        code { background: var(--surface-ground); padding: .1rem .35rem; border-radius: 4px; font-size: .8rem; }

        .phone-chip-list { display: flex; flex-wrap: wrap; gap: 8px; }
        .phone-chip { display: flex; align-items: center; gap: 6px; background: var(--surface-ground); border: 1px solid var(--surface-border); border-radius: 20px; padding: 4px 10px 4px 8px; font-size: 13px; color: var(--text-color); }
        .chip-remove { background: none; border: none; cursor: pointer; color: var(--text-color-secondary); font-size: 16px; line-height: 1; padding: 0 2px; }
        .chip-remove:hover { color: var(--p-red-500); }

        .results-table { border: 1px solid var(--surface-border); border-radius: 8px; overflow: hidden; }
        .results-header { display: grid; grid-template-columns: 1fr auto 1fr; gap: 12px; padding: 8px 12px; background: var(--surface-ground); font-size: 11px; font-weight: 600; text-transform: uppercase; color: var(--text-color-secondary); }
        .results-row { display: grid; grid-template-columns: 1fr auto 1fr; gap: 12px; padding: 8px 12px; align-items: center; border-top: 1px solid var(--surface-border); font-size: 13px; }
    `]
})
export class WhatsAppComponent implements OnInit {
    private whatsAppSvc = inject(WhatsAppService);
    private toast       = inject(ToastService);
    private fb          = inject(FormBuilder);

    // ── Status ────────────────────────────────────────────────────────────────
    status        = signal<WhatsAppStatusDto | null>(null);
    statusLoading = signal(false);

    // ── Single form ───────────────────────────────────────────────────────────
    singleForm = this.fb.group({
        phoneNumber: ['', [Validators.required, Validators.pattern(/^\d{7,15}$/)]],
        message:     ['', [Validators.required, Validators.maxLength(4000)]]
    });
    singleLoading = signal(false);
    singleError   = signal('');
    singleSuccess = signal('');

    // ── Bulk ──────────────────────────────────────────────────────────────────
    bulkPhoneInput = '';
    bulkPhones     = signal<string[]>([]);
    bulkMessage    = '';
    bulkLoading    = signal(false);
    bulkResults    = signal<WhatsAppSendResult[]>([]);

    ngOnInit(): void { this.loadStatus(); }

    // ── Status ────────────────────────────────────────────────────────────────
    loadStatus(): void {
        this.statusLoading.set(true);
        this.whatsAppSvc.getStatus().subscribe({
            next: res => {
                if (res.success) this.status.set(res.data);
                this.statusLoading.set(false);
            },
            error: () => this.statusLoading.set(false)
        });
    }

    // ── Single send ───────────────────────────────────────────────────────────
    sendSingle(): void {
        if (this.singleForm.invalid) return;
        this.singleLoading.set(true);
        this.singleError.set('');
        this.singleSuccess.set('');

        const v = this.singleForm.value;
        this.whatsAppSvc.send({ phoneNumber: v.phoneNumber!, message: v.message! }).subscribe({
            next: res => {
                if (res.success) {
                    this.singleSuccess.set(`Message পাঠানো হয়েছে! ID: ${res.data?.messageId ?? '—'}`);
                    this.singleForm.reset();
                } else {
                    this.singleError.set(res.message ?? 'পাঠানো সম্ভব হয়নি।');
                }
                this.singleLoading.set(false);
            },
            error: err => {
                this.singleError.set(err?.error?.message ?? 'Connection error। Backend চালু আছে কিনা দেখুন।');
                this.singleLoading.set(false);
            }
        });
    }

    // ── Bulk ──────────────────────────────────────────────────────────────────
    addBulkPhone(): void {
        const digits = this.bulkPhoneInput.replace(/\D/g, '');
        if (!digits || digits.length < 7) return;
        if (this.bulkPhones().includes(digits)) {
            this.bulkPhoneInput = '';
            return;
        }
        if (this.bulkPhones().length >= 50) {
            this.toast.warn('Maximum 50 numbers allowed.');
            return;
        }
        this.bulkPhones.update(p => [...p, digits]);
        this.bulkPhoneInput = '';
    }

    removePhone(phone: string): void {
        this.bulkPhones.update(p => p.filter(x => x !== phone));
    }

    sendBulk(): void {
        if (!this.bulkPhones().length || !this.bulkMessage.trim()) return;
        this.bulkLoading.set(true);
        this.bulkResults.set([]);

        this.whatsAppSvc.sendBulk({
            phoneNumbers: this.bulkPhones(),
            message:      this.bulkMessage
        }).subscribe({
            next: res => {
                this.bulkResults.set(res.data ?? []);
                const ok = (res.data ?? []).filter(r => r.success).length;
                this.toast.success(`${ok}/${res.data?.length} message সফলভাবে পাঠানো হয়েছে!`);
                this.bulkLoading.set(false);
            },
            error: err => {
                this.toast.error(err?.error?.message ?? 'Bulk send failed.');
                this.bulkLoading.set(false);
            }
        });
    }
}
