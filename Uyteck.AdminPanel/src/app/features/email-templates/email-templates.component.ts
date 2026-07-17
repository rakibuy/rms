import { Component, inject, signal, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { TextareaModule } from 'primeng/textarea';
import { TagModule } from 'primeng/tag';
import { MessageModule } from 'primeng/message';
import { DividerModule } from 'primeng/divider';
import { TooltipModule } from 'primeng/tooltip';
import { EmailTemplateService } from './services/email-template.service';
import { ToastService } from '@/app/core/services/toast.service';
import { EmailTemplateDto } from './models/email-template.models';

const PLACEHOLDERS: Record<string, string[]> = {
    PasswordReset:    ['{{AppName}}', '{{Username}}', '{{ResetUrl}}'],
    EmailConfirmation:['{{AppName}}', '{{Username}}', '{{ConfirmUrl}}'],
    Welcome:          ['{{AppName}}', '{{Username}}', '{{FrontendUrl}}'],
    AccountCreated:   ['{{AppName}}', '{{Username}}', '{{TempPassword}}', '{{FrontendUrl}}'],
    PasswordChanged:  ['{{AppName}}', '{{Username}}', '{{CurrentDate}}', '{{FrontendUrl}}'],
};

@Component({
    selector: 'app-email-templates',
    standalone: true,
    imports: [CommonModule, FormsModule, ButtonModule, InputTextModule, TextareaModule, TagModule, MessageModule, DividerModule, TooltipModule],
    template: `
    <div class="flex gap-5" style="max-width:1100px;margin:0 auto">

        <!-- ── Left: Template List ── -->
        <div class="template-list-panel">
            <div class="panel-header">
                <i class="pi pi-envelope"></i> Email Templates
            </div>

            @if (listLoading()) {
                <div class="flex justify-center py-6"><i class="pi pi-spin pi-spinner text-primary"></i></div>
            }

            @for (t of templates(); track t.name) {
                <div class="template-item" [class.active]="selected()?.name === t.name" (click)="selectTemplate(t)">
                    <div class="flex items-center justify-between">
                        <span class="font-semibold text-sm">{{ t.displayName }}</span>
                        @if (t.isCustomized) {
                            <p-tag value="Custom" severity="warn" />
                        }
                    </div>
                    <div class="text-xs text-muted-color mt-1">{{ t.description }}</div>
                </div>
            }
        </div>

        <!-- ── Right: Editor ── -->
        <div class="editor-panel flex-1">
            @if (!selected()) {
                <div class="empty-state">
                    <i class="pi pi-envelope" style="font-size:3rem;opacity:.25"></i>
                    <p class="mt-3 text-muted-color">Left side থেকে একটি template select করুন</p>
                </div>
            } @else {

            <div class="flex items-center justify-between mb-4 flex-wrap gap-3">
                <div>
                    <h3 class="text-lg font-bold m-0">{{ selected()!.displayName }}</h3>
                    <p class="text-muted-color text-sm m-0 mt-1">{{ selected()!.description }}</p>
                </div>
                <div class="flex gap-2">
                    <p-button label="Reset Default" icon="pi pi-refresh" severity="secondary" size="small"
                              [outlined]="true" [loading]="resetting()" (onClick)="resetDefault()" />
                    <p-button label="Save" icon="pi pi-check" size="small"
                              [loading]="saving()" (onClick)="save()" />
                </div>
            </div>

            <!-- Placeholders guide -->
            <div class="placeholders-bar mb-4">
                <span class="text-xs text-muted-color mr-2">Available placeholders:</span>
                @for (p of getPlaceholders(); track p) {
                    <code class="placeholder-badge" (click)="insertPlaceholder(p)" [pTooltip]="'Click to copy'" tooltipPosition="top">{{ p }}</code>
                }
            </div>

            <!-- Subject -->
            <div class="field mb-4">
                <label class="field-label">Subject</label>
                <input pInputText [(ngModel)]="editSubject" placeholder="Email subject line..." class="w-full" />
            </div>

            <!-- Body / HTML Editor -->
            <div class="field mb-4">
                <div class="flex items-center justify-between mb-1">
                    <label class="field-label">HTML Body</label>
                    <div class="flex gap-2">
                        <p-button [label]="previewMode() ? 'Edit' : 'Preview'"
                                  [icon]="previewMode() ? 'pi pi-code' : 'pi pi-eye'"
                                  size="small" severity="secondary" [text]="true"
                                  (onClick)="togglePreview()" />
                    </div>
                </div>

                @if (!previewMode()) {
                    <textarea [(ngModel)]="editBody" rows="20"
                              class="w-full font-mono text-sm"
                              style="resize:vertical;min-height:400px"
                              placeholder="HTML body...">
                    </textarea>
                } @else {
                    <div class="html-preview" [innerHTML]="editBody"></div>
                }
            </div>

            <!-- Test Email -->
            <p-divider />
            <div class="flex items-center gap-3 flex-wrap">
                <span class="text-sm text-muted-color">Test করুন:</span>
                <input pInputText [(ngModel)]="testEmail" placeholder="your@email.com" style="width:220px" />
                <p-button label="Send Test Email" icon="pi pi-send" size="small" severity="secondary"
                          [loading]="sendingTest()"
                          [disabled]="!testEmail || sendingTest()"
                          (onClick)="sendTest()" />
            </div>
            @if (testMsg()) {
                <p-message [severity]="testSuccess() ? 'success' : 'error'" [text]="testMsg()!" styleClass="w-full mt-3" />
            }

            }
        </div>
    </div>
    `,
    styles: [`
        .template-list-panel { width: 240px; flex-shrink: 0; background: var(--surface-card); border-radius: 12px; padding: 0; overflow: hidden; box-shadow: 0 1px 6px rgba(0,0,0,.06); height: fit-content; }
        .panel-header { font-size: .7rem; font-weight: 700; text-transform: uppercase; letter-spacing: .07em; color: var(--text-color-secondary); display: flex; align-items: center; gap: 6px; padding: .875rem 1rem; border-bottom: 1px solid var(--surface-border); }
        .template-item { padding: .75rem 1rem; cursor: pointer; transition: background .12s; border-bottom: 1px solid var(--surface-border); }
        .template-item:hover { background: var(--surface-hover); }
        .template-item.active { background: var(--p-primary-50, rgba(99,102,241,.06)); border-left: 3px solid var(--p-primary-color); }

        .editor-panel { background: var(--surface-card); border-radius: 12px; padding: 1.5rem; box-shadow: 0 1px 6px rgba(0,0,0,.06); min-height: 500px; }

        .field { display: flex; flex-direction: column; gap: .35rem; }
        .field-label { font-size: .7rem; font-weight: 600; text-transform: uppercase; letter-spacing: .04em; color: var(--text-color-secondary); }

        .placeholders-bar { display: flex; align-items: center; flex-wrap: wrap; gap: 5px; padding: 8px 12px; background: var(--surface-ground); border-radius: 8px; }
        .placeholder-badge { background: var(--surface-card); border: 1px solid var(--surface-border); border-radius: 6px; padding: 2px 8px; font-size: 11px; cursor: pointer; color: var(--p-primary-color); font-family: monospace; }
        .placeholder-badge:hover { background: var(--surface-hover); }

        .html-preview { border: 1px solid var(--surface-border); border-radius: 8px; padding: 1rem; min-height: 400px; background: white; overflow: auto; }

        .empty-state { display: flex; flex-direction: column; align-items: center; justify-content: center; min-height: 400px; color: var(--text-color-secondary); }
    `]
})
export class EmailTemplatesComponent implements OnInit {
    private svc   = inject(EmailTemplateService);
    private toast = inject(ToastService);

    templates   = signal<EmailTemplateDto[]>([]);
    selected    = signal<EmailTemplateDto | null>(null);
    listLoading = signal(false);
    saving      = signal(false);
    resetting   = signal(false);
    sendingTest = signal(false);
    previewMode = signal(false);

    editSubject = '';
    editBody    = '';
    testEmail   = '';
    testMsg     = signal('');
    testSuccess = signal(false);

    ngOnInit(): void { this.loadTemplates(); }

    loadTemplates(): void {
        this.listLoading.set(true);
        this.svc.getAll().subscribe({
            next: res => { this.templates.set(res.data ?? []); this.listLoading.set(false); },
            error: () => this.listLoading.set(false)
        });
    }

    selectTemplate(t: EmailTemplateDto): void {
        this.selected.set(t);
        this.editSubject = t.subject;
        this.editBody    = t.body;
        this.previewMode.set(false);
        this.testMsg.set('');
    }

    getPlaceholders(): string[] {
        return PLACEHOLDERS[this.selected()?.name ?? ''] ?? ['{{AppName}}', '{{Username}}'];
    }

    togglePreview(): void { this.previewMode.update(v => !v); }

    insertPlaceholder(p: string): void {
        navigator.clipboard.writeText(p).then(() => this.toast.info(`${p} copied!`));
    }

    save(): void {
        const t = this.selected();
        if (!t) return;
        this.saving.set(true);
        this.svc.upsert({ name: t.name, subject: this.editSubject, body: this.editBody }).subscribe({
            next: res => {
                if (res.success) {
                    this.toast.success('Template saved!');
                    this.templates.update(list => list.map(x => x.name === t.name
                        ? { ...x, subject: this.editSubject, body: this.editBody, isCustomized: true }
                        : x));
                    this.selected.update(s => s ? { ...s, isCustomized: true } : s);
                } else {
                    this.toast.error(res.message ?? 'Save failed.');
                }
                this.saving.set(false);
            },
            error: () => { this.toast.error('Save failed.'); this.saving.set(false); }
        });
    }

    resetDefault(): void {
        const t = this.selected();
        if (!t || !confirm('Default template-এ reset করবেন?')) return;
        this.resetting.set(true);
        this.svc.reset(t.name).subscribe({
            next: res => {
                if (res.success && res.data) {
                    this.editSubject = res.data.subject;
                    this.editBody    = res.data.body;
                    this.selected.set(res.data);
                    this.toast.success('Reset to default!');
                }
                this.resetting.set(false);
            },
            error: () => { this.toast.error('Reset failed.'); this.resetting.set(false); }
        });
    }

    sendTest(): void {
        const t = this.selected();
        if (!t || !this.testEmail) return;
        this.sendingTest.set(true);
        this.testMsg.set('');
        this.svc.sendTest({ templateName: t.name, toEmail: this.testEmail }).subscribe({
            next: res => {
                this.testSuccess.set(res.success);
                this.testMsg.set(res.message ?? (res.success ? 'Test email sent!' : 'Failed to send.'));
                this.sendingTest.set(false);
            },
            error: err => {
                this.testSuccess.set(false);
                this.testMsg.set(err?.error?.message ?? 'Connection error.');
                this.sendingTest.set(false);
            }
        });
    }
}
