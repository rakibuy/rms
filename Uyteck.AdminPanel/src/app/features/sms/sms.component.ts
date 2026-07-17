import { Component, inject, signal, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule, ReactiveFormsModule, FormBuilder, Validators } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { TextareaModule } from 'primeng/textarea';
import { MessageModule } from 'primeng/message';
import { DividerModule } from 'primeng/divider';
import { TagModule } from 'primeng/tag';
import { ToastService } from '@/app/core/services/toast.service';
import { SmsService } from './services/sms.service';
import { SmsSendResult, SmsStatusDto } from './models/sms.models';

@Component({
    selector: 'app-sms',
    standalone: true,
    imports: [CommonModule, FormsModule, ReactiveFormsModule, ButtonModule, InputTextModule, TextareaModule, MessageModule, DividerModule, TagModule],
    template: `
    <div class="flex flex-col gap-5" style="max-width:800px;margin:0 auto">

        <!-- Header -->
        <div class="card p-5">
            <div class="flex items-center gap-4 flex-wrap">
                <div class="sms-icon-wrap">
                    <i class="pi pi-mobile" style="font-size:1.75rem;color:#059669"></i>
                </div>
                <div>
                    <h2 class="text-xl font-bold m-0">SMS Gateway</h2>
                    <p class="text-muted-color text-sm m-0 mt-1">SSL Wireless — Bangladesh SMS Provider</p>
                </div>
                <div class="ml-auto flex items-center gap-2">
                    @if (statusLoading()) {
                        <span class="text-sm text-muted-color"><i class="pi pi-spin pi-spinner mr-1"></i>Checking...</span>
                    } @else if (status()) {
                        <p-tag [value]="status()!.isConfigured ? 'Configured' : 'Not Configured'"
                               [severity]="status()!.isConfigured ? 'success' : 'warn'" />
                    }
                    <p-button icon="pi pi-refresh" [rounded]="true" [text]="true" size="small"
                              [loading]="statusLoading()" (onClick)="loadStatus()" />
                </div>
            </div>
        </div>

        <!-- Setup Guide -->
        @if (!status()?.isConfigured && !statusLoading()) {
        <div class="card p-5">
            <div class="section-title"><i class="pi pi-info-circle"></i> Setup</div>
            <ol class="setup-list">
                <li><strong>sslwireless.com</strong>-এ account খুলুন → SMS API plan কিনুন</li>
                <li>API Token এবং Sender ID সংগ্রহ করুন</li>
                <li>
                    <code>appsettings.json</code>-এ বসান:
                    <div class="code-block mt-2">
                        <pre>"SslWireless": &#123;
  "ApiToken": "আপনার API token",
  "SenderID": "COMPANY"
&#125;</pre>
                    </div>
                </li>
                <li>Backend restart করুন</li>
            </ol>
            <p class="mt-3 text-sm text-muted-color">
                <strong>Alternative providers:</strong> Shohoz, BulkSMSBD, InfoBip (same API pattern, just change the URL in SslWirelessSmsService.cs)
            </p>
        </div>
        }

        <!-- Single SMS -->
        <div class="card p-5">
            <div class="section-title"><i class="pi pi-send"></i> Single SMS পাঠান</div>
            <form [formGroup]="singleForm" (ngSubmit)="sendSingle()">
                <div class="flex flex-col gap-4">
                    <div class="field">
                        <label class="field-label">Phone Number (country code সহ)</label>
                        <input pInputText formControlName="phoneNumber" placeholder="8801712345678" class="w-full" />
                        <small class="text-muted-color">BD: <code>8801XXXXXXXXX</code> বা শুধু <code>01XXXXXXXXX</code></small>
                    </div>
                    <div class="field">
                        <label class="field-label">Message</label>
                        <textarea pTextarea formControlName="message" rows="4" class="w-full"
                                  placeholder="SMS text (160 char = 1 part)..." style="resize:vertical"></textarea>
                        <small class="text-right text-muted-color block">
                            {{ charCount() }} chars · {{ smsPartsCount() }} part(s)
                        </small>
                    </div>
                    @if (singleError()) { <p-message severity="error" [text]="singleError()!" styleClass="w-full" /> }
                    @if (singleSuccess()) { <p-message severity="success" [text]="singleSuccess()!" styleClass="w-full" /> }
                    <div class="flex justify-end">
                        <p-button type="submit" label="SMS পাঠান" icon="pi pi-send"
                                  [loading]="singleLoading()"
                                  [disabled]="singleForm.invalid || singleLoading()" />
                    </div>
                </div>
            </form>
        </div>

        <p-divider align="center"><span class="text-muted-color text-sm">অথবা</span></p-divider>

        <!-- Bulk SMS -->
        <div class="card p-5">
            <div class="section-title"><i class="pi pi-users"></i> Bulk SMS</div>
            <div class="flex flex-col gap-4">
                <div class="field">
                    <label class="field-label">Phone Numbers</label>
                    <div class="flex gap-2">
                        <input pInputText [(ngModel)]="bulkPhoneInput" placeholder="8801712345678"
                               class="flex-1" (keyup.enter)="addPhone()" />
                        <p-button label="Add" icon="pi pi-plus" severity="secondary" [outlined]="true" (onClick)="addPhone()" />
                    </div>
                    <small class="text-muted-color">Max 100 নম্বর</small>
                </div>

                @if (bulkPhones().length > 0) {
                    <div class="phone-list">
                        @for (p of bulkPhones(); track p) {
                            <div class="phone-chip">
                                <i class="pi pi-mobile text-green-500 text-xs"></i>
                                {{ p }}
                                <button class="chip-remove" (click)="removePhone(p)" type="button">×</button>
                            </div>
                        }
                    </div>
                    <div class="text-sm text-muted-color">{{ bulkPhones().length }} নম্বর</div>
                }

                <div class="field">
                    <label class="field-label">Message</label>
                    <textarea pTextarea [(ngModel)]="bulkMessage" rows="3" class="w-full" style="resize:vertical"></textarea>
                </div>

                @if (bulkResults().length > 0) {
                    <div class="results-wrap">
                        @for (r of bulkResults(); track r.phoneNumber) {
                            <div class="result-row">
                                <span class="text-sm">{{ r.phoneNumber }}</span>
                                <p-tag [value]="r.success ? 'Sent' : 'Failed'"
                                       [severity]="r.success ? 'success' : 'danger'" />
                                <span class="text-xs text-muted-color">{{ r.messageId || r.error || '' }}</span>
                            </div>
                        }
                    </div>
                }

                <div class="flex justify-end">
                    <p-button [label]="'Send to ' + bulkPhones().length + ' numbers'"
                              icon="pi pi-send"
                              [loading]="bulkLoading()"
                              [disabled]="!bulkPhones().length || !bulkMessage.trim() || bulkLoading()"
                              (onClick)="sendBulk()" />
                </div>
            </div>
        </div>

    </div>
    `,
    styles: [`
        .card { background: var(--surface-card); border-radius: 12px; padding: 1.25rem; box-shadow: 0 1px 6px rgba(0,0,0,.06); }
        .sms-icon-wrap { width: 52px; height: 52px; border-radius: 12px; background: #d1fae5; display: flex; align-items: center; justify-content: center; flex-shrink: 0; }
        .section-title { font-size: .7rem; font-weight: 700; text-transform: uppercase; letter-spacing: .07em; color: var(--text-color-secondary); display: flex; align-items: center; gap: .4rem; margin-bottom: 1rem; }
        .field { display: flex; flex-direction: column; gap: .35rem; }
        .field-label { font-size: .7rem; font-weight: 600; text-transform: uppercase; letter-spacing: .04em; color: var(--text-color-secondary); }
        .setup-list { padding-left: 1.5rem; display: flex; flex-direction: column; gap: .75rem; font-size: .875rem; }
        .code-block { background: var(--surface-ground); border: 1px solid var(--surface-border); border-radius: 8px; padding: .75rem; }
        .code-block pre { margin: 0; font-size: .8rem; font-family: monospace; color: var(--text-color); }
        code { background: var(--surface-ground); padding: .1rem .3rem; border-radius: 4px; font-size: .8rem; }
        .phone-list { display: flex; flex-wrap: wrap; gap: 6px; }
        .phone-chip { display: flex; align-items: center; gap: 5px; background: var(--surface-ground); border: 1px solid var(--surface-border); border-radius: 20px; padding: 3px 10px; font-size: 12px; color: var(--text-color); }
        .chip-remove { background: none; border: none; cursor: pointer; color: var(--text-color-secondary); font-size: 15px; padding: 0 2px; }
        .chip-remove:hover { color: var(--p-red-500); }
        .results-wrap { border: 1px solid var(--surface-border); border-radius: 8px; overflow: hidden; }
        .result-row { display: grid; grid-template-columns: 1fr auto 1fr; gap: 10px; padding: 7px 12px; align-items: center; border-bottom: 1px solid var(--surface-border); font-size: 12px; }
        .result-row:last-child { border-bottom: none; }
    `]
})
export class SmsComponent implements OnInit {
    private smsSvc = inject(SmsService);
    private toast  = inject(ToastService);
    private fb     = inject(FormBuilder);

    status        = signal<SmsStatusDto | null>(null);
    statusLoading = signal(false);
    singleLoading = signal(false);
    singleError   = signal('');
    singleSuccess = signal('');
    bulkLoading   = signal(false);
    bulkPhones    = signal<string[]>([]);
    bulkResults   = signal<SmsSendResult[]>([]);

    bulkPhoneInput = '';
    bulkMessage    = '';

    singleForm = this.fb.group({
        phoneNumber: ['', [Validators.required, Validators.pattern(/^\d{7,15}$/)]],
        message:     ['', [Validators.required, Validators.maxLength(612)]]
    });

    charCount    = () => this.singleForm.get('message')?.value?.length ?? 0;
    smsPartsCount = () => Math.ceil((this.charCount() || 1) / 160);

    ngOnInit(): void { this.loadStatus(); }

    loadStatus(): void {
        this.statusLoading.set(true);
        this.smsSvc.getStatus().subscribe({
            next: res => { if (res.success) this.status.set(res.data); this.statusLoading.set(false); },
            error: () => this.statusLoading.set(false)
        });
    }

    sendSingle(): void {
        if (this.singleForm.invalid) return;
        this.singleLoading.set(true);
        this.singleError.set('');
        this.singleSuccess.set('');
        const v = this.singleForm.value;
        this.smsSvc.send({ phoneNumber: v.phoneNumber!, message: v.message! }).subscribe({
            next: res => {
                if (res.success) {
                    this.singleSuccess.set(`SMS পাঠানো হয়েছে! ID: ${res.data?.messageId ?? '—'}`);
                    this.singleForm.reset();
                } else {
                    this.singleError.set(res.message ?? 'Failed.');
                }
                this.singleLoading.set(false);
            },
            error: err => { this.singleError.set(err?.error?.message ?? 'Error.'); this.singleLoading.set(false); }
        });
    }

    addPhone(): void {
        const d = this.bulkPhoneInput.replace(/\D/g, '');
        if (!d || d.length < 7 || this.bulkPhones().includes(d) || this.bulkPhones().length >= 100) return;
        this.bulkPhones.update(p => [...p, d]);
        this.bulkPhoneInput = '';
    }

    removePhone(p: string): void { this.bulkPhones.update(phones => phones.filter(x => x !== p)); }

    sendBulk(): void {
        if (!this.bulkPhones().length || !this.bulkMessage.trim()) return;
        this.bulkLoading.set(true);
        this.bulkResults.set([]);
        this.smsSvc.sendBulk({ phoneNumbers: this.bulkPhones(), message: this.bulkMessage }).subscribe({
            next: res => {
                this.bulkResults.set(res.data ?? []);
                const ok = (res.data ?? []).filter(r => r.success).length;
                this.toast.success(`${ok}/${res.data?.length} SMS পাঠানো হয়েছে!`);
                this.bulkLoading.set(false);
            },
            error: err => { this.toast.error(err?.error?.message ?? 'Bulk send failed.'); this.bulkLoading.set(false); }
        });
    }
}
