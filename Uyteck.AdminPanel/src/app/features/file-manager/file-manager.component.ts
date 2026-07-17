import { Component, inject, signal, OnInit, ElementRef, ViewChild } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ButtonModule } from 'primeng/button';
import { TagModule } from 'primeng/tag';
import { SelectButtonModule } from 'primeng/selectbutton';
import { TooltipModule } from 'primeng/tooltip';
import { ProgressBarModule } from 'primeng/progressbar';
import { MessageModule } from 'primeng/message';
import { ToastService } from '@/app/core/services/toast.service';
import { FileManagerService } from './services/file.service';
import { FileInfoDto } from './models/file.models';

const FOLDERS = ['general', 'avatars', 'documents', 'images'];
const IMAGE_TYPES = ['image/jpeg', 'image/png', 'image/gif', 'image/webp', 'image/svg+xml'];

@Component({
    selector: 'app-file-manager',
    standalone: true,
    imports: [CommonModule, FormsModule, ButtonModule, TagModule, SelectButtonModule, TooltipModule, ProgressBarModule, MessageModule],
    template: `
    <div class="card" style="max-width:1100px;margin:0 auto">

        <!-- ── Header ── -->
        <div class="flex items-center justify-between gap-4 mb-5 flex-wrap">
            <div>
                <h2 class="text-xl font-bold m-0">File Manager</h2>
                <p class="text-muted-color text-sm m-0 mt-1">{{ files().length }} files · {{ totalSize() }}</p>
            </div>
            <p-button label="Upload File" icon="pi pi-upload" (onClick)="fileInput.click()" />
            <input #fileInput type="file" class="hidden"
                   [accept]="'.jpg,.jpeg,.png,.gif,.webp,.svg,.pdf,.doc,.docx,.xlsx,.csv,.txt,.zip'"
                   (change)="onFileSelected($event)" />
        </div>

        <!-- ── Folder Tabs ── -->
        <div class="folder-tabs mb-5">
            <button class="folder-tab" [class.active]="activeFolder() === null" (click)="setFolder(null)">
                <i class="pi pi-th-large"></i> All
            </button>
            @for (f of folders; track f) {
                <button class="folder-tab" [class.active]="activeFolder() === f" (click)="setFolder(f)">
                    <i class="pi pi-folder"></i> {{ f }}
                </button>
            }
        </div>

        <!-- ── Upload Progress ── -->
        @if (uploading()) {
            <div class="mb-4">
                <div class="text-sm text-muted-color mb-1">Uploading {{ uploadingFileName() }}...</div>
                <p-progressBar mode="indeterminate" styleClass="h-1" />
            </div>
        }

        <!-- ── Upload to folder selector (shown during upload) ── -->
        @if (pendingFile()) {
            <div class="upload-panel mb-5">
                <div class="flex items-center gap-3 flex-wrap">
                    <i class="pi pi-file text-primary text-2xl"></i>
                    <div class="flex-1">
                        <div class="font-semibold">{{ pendingFile()!.name }}</div>
                        <div class="text-sm text-muted-color">{{ formatBytes(pendingFile()!.size) }}</div>
                    </div>
                    <div class="flex items-center gap-2">
                        <label class="text-sm text-muted-color">Folder:</label>
                        <select [(ngModel)]="uploadFolder" class="p-inputtext text-sm py-1">
                            @for (f of folders; track f) {
                                <option [value]="f">{{ f }}</option>
                            }
                        </select>
                    </div>
                    <p-button label="Upload" icon="pi pi-check" [loading]="uploading()" (onClick)="doUpload()" />
                    <p-button icon="pi pi-times" severity="secondary" [outlined]="true" [rounded]="true"
                              (onClick)="pendingFile.set(null)" />
                </div>
            </div>
        }

        <!-- ── File Grid ── -->
        @if (loading()) {
            <div class="flex justify-center py-10">
                <i class="pi pi-spin pi-spinner text-primary" style="font-size:2rem"></i>
            </div>
        } @else if (filteredFiles().length === 0) {
            <div class="empty-state">
                <i class="pi pi-inbox" style="font-size:3rem;opacity:.3"></i>
                <p class="mt-3 text-muted-color">No files found. Upload your first file.</p>
            </div>
        } @else {
            <div class="file-grid">
                @for (file of filteredFiles(); track file.url) {
                    <div class="file-card">
                        <!-- Thumbnail / Icon -->
                        <div class="file-thumb">
                            @if (isImage(file)) {
                                <img [src]="file.url" [alt]="file.fileName" loading="lazy"
                                     (error)="onImgError($event)" />
                            } @else {
                                <i [class]="fileIcon(file)" style="font-size:2.5rem;opacity:.6"></i>
                            }
                        </div>

                        <!-- Info -->
                        <div class="file-info">
                            <div class="file-name" [title]="file.fileName">{{ file.fileName }}</div>
                            <div class="flex items-center gap-2 mt-1">
                                <p-tag [value]="file.folder" severity="secondary" />
                                <span class="text-xs text-muted-color">{{ file.sizeFormatted }}</span>
                            </div>
                        </div>

                        <!-- Actions -->
                        <div class="file-actions">
                            <p-button icon="pi pi-copy" size="small" [text]="true" [rounded]="true"
                                      pTooltip="Copy URL" tooltipPosition="top"
                                      (onClick)="copyUrl(file.url)" />
                            <a [href]="file.url" target="_blank" rel="noopener">
                                <p-button icon="pi pi-external-link" size="small" [text]="true" [rounded]="true"
                                          pTooltip="Open" tooltipPosition="top" />
                            </a>
                            <p-button icon="pi pi-trash" size="small" [text]="true" [rounded]="true"
                                      severity="danger"
                                      pTooltip="Delete" tooltipPosition="top"
                                      [loading]="deletingFile() === file.url"
                                      (onClick)="deleteFile(file)" />
                        </div>
                    </div>
                }
            </div>
        }
    </div>
    `,
    styles: [`
        .card { background: var(--surface-card); border-radius: 12px; padding: 1.5rem; box-shadow: 0 1px 6px rgba(0,0,0,.06); }

        .folder-tabs { display: flex; gap: 6px; flex-wrap: wrap; }
        .folder-tab { padding: 6px 14px; border-radius: 20px; border: 1px solid var(--surface-border); background: transparent; cursor: pointer; font-size: 13px; color: var(--text-color-secondary); transition: all .15s; display: flex; align-items: center; gap: 5px; }
        .folder-tab:hover { background: var(--surface-hover); }
        .folder-tab.active { background: var(--p-primary-color); color: white; border-color: var(--p-primary-color); }

        .upload-panel { background: var(--surface-ground); border: 1px dashed var(--p-primary-color); border-radius: 10px; padding: 1rem 1.25rem; }

        .file-grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(180px, 1fr)); gap: 12px; }
        .file-card { border: 1px solid var(--surface-border); border-radius: 10px; overflow: hidden; background: var(--surface-card); transition: box-shadow .15s; }
        .file-card:hover { box-shadow: 0 4px 16px rgba(0,0,0,.1); }

        .file-thumb { height: 120px; background: var(--surface-ground); display: flex; align-items: center; justify-content: center; overflow: hidden; }
        .file-thumb img { width: 100%; height: 100%; object-fit: cover; }

        .file-info { padding: 8px 10px 4px; }
        .file-name { font-size: 12px; font-weight: 500; white-space: nowrap; overflow: hidden; text-overflow: ellipsis; color: var(--text-color); }

        .file-actions { display: flex; justify-content: flex-end; gap: 2px; padding: 4px 6px 8px; }

        .empty-state { text-align: center; padding: 3rem 1rem; color: var(--text-color-secondary); }

        .hidden { display: none; }
    `]
})
export class FileManagerComponent implements OnInit {
    @ViewChild('fileInput') fileInputRef!: ElementRef<HTMLInputElement>;

    private svc   = inject(FileManagerService);
    private toast = inject(ToastService);

    folders     = FOLDERS;
    files       = signal<FileInfoDto[]>([]);
    loading     = signal(false);
    uploading   = signal(false);
    activeFolder= signal<string | null>(null);
    pendingFile = signal<File | null>(null);
    deletingFile= signal<string | null>(null);
    uploadingFileName = signal('');
    uploadFolder = 'general';

    filteredFiles = () => {
        const f = this.activeFolder();
        return f ? this.files().filter(x => x.folder === f) : this.files();
    };

    totalSize = () => {
        const bytes = this.files().reduce((s, f) => s + f.sizeBytes, 0);
        return bytes < 1024 * 1024
            ? `${(bytes / 1024).toFixed(1)} KB total`
            : `${(bytes / (1024 * 1024)).toFixed(1)} MB total`;
    };

    ngOnInit(): void { this.loadFiles(); }

    loadFiles(): void {
        this.loading.set(true);
        this.svc.list().subscribe({
            next: res => { this.files.set(res.data ?? []); this.loading.set(false); },
            error: () => this.loading.set(false)
        });
    }

    setFolder(f: string | null): void {
        this.activeFolder.set(f);
        if (f) this.uploadFolder = f;
    }

    onFileSelected(event: Event): void {
        const input = event.target as HTMLInputElement;
        const file  = input.files?.[0];
        if (!file) return;
        this.pendingFile.set(file);
        input.value = '';
    }

    doUpload(): void {
        const file = this.pendingFile();
        if (!file) return;
        this.uploading.set(true);
        this.uploadingFileName.set(file.name);

        this.svc.upload(file, this.uploadFolder).subscribe({
            next: res => {
                if (res.success && res.data?.file) {
                    this.files.update(f => [res.data!.file!, ...f]);
                    this.toast.success(`"${res.data.file.fileName}" uploaded!`);
                    this.pendingFile.set(null);
                } else {
                    this.toast.error(res.message ?? 'Upload failed.');
                }
                this.uploading.set(false);
            },
            error: err => {
                this.toast.error(err?.error?.message ?? 'Upload error.');
                this.uploading.set(false);
            }
        });
    }

    deleteFile(file: FileInfoDto): void {
        if (!confirm(`Delete "${file.fileName}"?`)) return;
        this.deletingFile.set(file.url);
        this.svc.delete(file.folder, file.fileName).subscribe({
            next: () => {
                this.files.update(f => f.filter(x => x.url !== file.url));
                this.toast.success('File deleted.');
                this.deletingFile.set(null);
            },
            error: () => { this.toast.error('Delete failed.'); this.deletingFile.set(null); }
        });
    }

    copyUrl(url: string): void {
        navigator.clipboard.writeText(url).then(() => this.toast.info('URL copied!'));
    }

    isImage(file: FileInfoDto): boolean {
        return IMAGE_TYPES.includes(file.contentType);
    }

    fileIcon(file: FileInfoDto): string {
        if (file.contentType.includes('pdf'))  return 'pi pi-file-pdf text-red-500';
        if (file.contentType.includes('word')) return 'pi pi-file-word text-blue-500';
        if (file.contentType.includes('excel') || file.contentType.includes('csv')) return 'pi pi-file-excel text-green-500';
        if (file.contentType.includes('zip'))  return 'pi pi-file-zip text-yellow-500';
        return 'pi pi-file text-muted-color';
    }

    onImgError(event: Event): void {
        (event.target as HTMLImageElement).style.display = 'none';
    }

    formatBytes(bytes: number): string {
        if (bytes < 1024) return `${bytes} B`;
        if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
        return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
    }
}
