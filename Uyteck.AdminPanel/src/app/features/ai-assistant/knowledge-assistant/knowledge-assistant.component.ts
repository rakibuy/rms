// ============================================================
// knowledge-assistant.component.ts
// AI-Powered Knowledge Assistant chat interface.
// Features: session sidebar, message bubbles, suggested questions,
// typing indicator, markdown support, auto-scroll, copy button.
// ============================================================
import {
    Component, inject, signal, computed, effect,
    ElementRef, ViewChild, AfterViewChecked, OnInit, ChangeDetectionStrategy
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';

// PrimeNG v21
import { ButtonModule } from 'primeng/button';
import { TextareaModule } from 'primeng/textarea';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { ConfirmationService, MessageService } from 'primeng/api';
import { ToastModule } from 'primeng/toast';
import { SkeletonModule } from 'primeng/skeleton';
import { TooltipModule } from 'primeng/tooltip';
import { DividerModule } from 'primeng/divider';

import { AiAssistantService } from '../ai-assistant.service';
import { AuthService } from '@/app/core/services/auth.service';
import { ChatSessionSummaryDto, UiChatMessage } from '../ai-assistant.models';

@Component({
    selector: 'app-knowledge-assistant',
    standalone: true,
    changeDetection: ChangeDetectionStrategy.OnPush,
    providers: [ConfirmationService, MessageService],
    imports: [
        CommonModule, FormsModule, RouterModule,
        ButtonModule, TextareaModule,
        ConfirmDialogModule, ToastModule, SkeletonModule,
        TooltipModule, DividerModule
    ],
    template: `
<div class="ai-assistant-layout">
    <p-toast position="top-right" />
    <p-confirmDialog />

    <!-- ═══════════════════════════════════════════════════════
         LEFT SIDEBAR: Session List
    ═══════════════════════════════════════════════════════ -->
    <aside class="ai-sidebar" [class.collapsed]="sidebarCollapsed()">
        <!-- Sidebar header -->
        <div class="sidebar-header">
            @if (!sidebarCollapsed()) {
                <h3 class="sidebar-title">
                    <i class="pi pi-comments"></i> Conversations
                </h3>
            }
            <button
                class="p-button p-button-text p-button-sm sidebar-toggle"
                (click)="toggleSidebar()"
                [pTooltip]="sidebarCollapsed() ? 'Expand sidebar' : 'Collapse sidebar'"
                tooltipPosition="right">
                <i class="pi" [class.pi-chevron-right]="sidebarCollapsed()" [class.pi-chevron-left]="!sidebarCollapsed()"></i>
            </button>
        </div>

        @if (!sidebarCollapsed()) {
            <!-- New Chat button -->
            <button class="p-button p-button-outlined new-chat-btn" (click)="startNewChat()">
                <i class="pi pi-plus"></i>
                <span>New Chat</span>
            </button>

            <!-- Session list -->
            <div class="session-list">
                @if (sessionsLoading()) {
                    @for (i of [1,2,3,4]; track i) {
                        <div class="session-skeleton">
                            <p-skeleton height="48px" borderRadius="8px" />
                        </div>
                    }
                } @else if (sessions().length === 0) {
                    <div class="no-sessions">
                        <i class="pi pi-comment-o"></i>
                        <p>No conversations yet</p>
                        <small>Start a new chat to begin</small>
                    </div>
                } @else {
                    @for (session of sessions(); track session.id) {
                        <div
                            class="session-item"
                            [class.active]="currentSessionId() === session.id"
                            (click)="loadSession(session.id)"
                            [pTooltip]="session.title"
                            tooltipPosition="right">
                            <div class="session-item-content">
                                <div class="session-title">{{ session.title }}</div>
                                <div class="session-meta">
                                    <span class="session-date">{{ formatDate(session.lastMessageAt) }}</span>
                                    <span class="session-count">
                                        <i class="pi pi-comment"></i>
                                        {{ session.messageCount }}
                                    </span>
                                </div>
                            </div>
                            <button
                                class="session-delete-btn"
                                (click)="$event.stopPropagation(); confirmDeleteSession(session)"
                                pTooltip="Delete session"
                                tooltipPosition="right">
                                <i class="pi pi-trash"></i>
                            </button>
                        </div>
                    }
                }
            </div>

            <!-- Admin: Rebuild vectors -->
            @if (canRebuild()) {
                <div class="sidebar-footer">
                    <p-divider />
                    <button
                        class="p-button p-button-text p-button-sm rebuild-btn"
                        (click)="rebuildVectors()"
                        [disabled]="rebuilding()"
                        pTooltip="Rebuild all vector embeddings"
                        tooltipPosition="right">
                        <i class="pi" [class.pi-sync]="!rebuilding()" [class.pi-spinner]="rebuilding()" [class.pi-spin]="rebuilding()"></i>
                        <span>{{ rebuilding() ? 'Rebuilding...' : 'Rebuild Vectors' }}</span>
                    </button>
                </div>
            }
        }
    </aside>

    <!-- ═══════════════════════════════════════════════════════
         MAIN CHAT AREA
    ═══════════════════════════════════════════════════════ -->
    <main class="ai-chat-main">
        <!-- Chat header -->
        <div class="chat-header">
            <div class="chat-header-left">
                <button
                    class="p-button p-button-text p-button-sm mobile-menu-btn"
                    (click)="toggleSidebar()">
                    <i class="pi pi-bars"></i>
                </button>
                <div class="chat-title-area">
                    <i class="pi pi-bolt ai-icon"></i>
                    <div>
                        <h2 class="chat-title">{{ currentSessionTitle() || 'AI Knowledge Assistant' }}</h2>
                        <p class="chat-subtitle">Powered by Gemini 2.5-flash + pgvector semantic search</p>
                    </div>
                </div>
            </div>
            @if (currentSessionId()) {
                <button
                    class="p-button p-button-text p-button-sm"
                    (click)="startNewChat()"
                    pTooltip="Start new conversation">
                    <i class="pi pi-plus"></i>
                    New Chat
                </button>
            }
        </div>

        <!-- Messages area -->
        <div class="messages-area" #messagesContainer>
            @if (messagesLoading()) {
                <!-- Loading session messages -->
                <div class="messages-loading">
                    @for (i of [1,2,3]; track i) {
                        <div class="message-skeleton" [class.user-skeleton]="i % 2 === 0">
                            <p-skeleton [width]="i % 2 === 0 ? '60%' : '80%'" height="80px" borderRadius="12px" />
                        </div>
                    }
                </div>
            } @else if (messages().length === 0) {
                <!-- Empty state / welcome screen -->
                <div class="welcome-screen">
                    <div class="welcome-icon">
                        <i class="pi pi-bolt"></i>
                    </div>
                    <h2>How can I help you today?</h2>
                    <p class="welcome-desc">
                        Ask me anything about users, roles, menus, and system configuration.
                        I search the knowledge base and provide accurate answers.
                    </p>
                    <p class="welcome-lang">
                        <i class="pi pi-globe"></i>
                        Supports <strong>English</strong> and <strong>বাংলা</strong>
                    </p>
                    <div class="example-questions">
                        @for (q of exampleQuestions; track q) {
                            <button class="example-chip" (click)="sendExampleQuestion(q)">
                                <i class="pi pi-send"></i>
                                {{ q }}
                            </button>
                        }
                    </div>
                </div>
            } @else {
                <!-- Message list -->
                <div class="message-list">
                    @for (msg of messages(); track msg.id) {
                        <div class="message-row" [class.user-row]="msg.role === 'user'" [class.assistant-row]="msg.role === 'assistant'">

                            <!-- Avatar -->
                            <div class="message-avatar" [class.user-avatar]="msg.role === 'user'" [class.ai-avatar]="msg.role === 'assistant'">
                                @if (msg.role === 'user') {
                                    <span class="avatar-letter">{{ userInitial() }}</span>
                                } @else {
                                    <i class="pi pi-bolt"></i>
                                }
                            </div>

                            <!-- Bubble -->
                            <div class="message-bubble-wrap">
                                @if (msg.isTyping) {
                                    <!-- Typing indicator -->
                                    <div class="message-bubble typing-bubble">
                                        <div class="typing-dots">
                                            <span></span><span></span><span></span>
                                        </div>
                                    </div>
                                } @else {
                                    <div class="message-bubble" [class.user-bubble]="msg.role === 'user'" [class.ai-bubble]="msg.role === 'assistant'">
                                        <!-- Content -->
                                        <div class="message-content" [innerHTML]="formatMessage(msg.content)"></div>

                                        <!-- Message footer -->
                                        <div class="message-footer">
                                            <span class="message-time">{{ formatTime(msg.createdAt) }}</span>
                                            @if (msg.responseTimeMs && msg.role === 'assistant') {
                                                <span class="response-time" pTooltip="Response time">
                                                    <i class="pi pi-clock"></i>
                                                    {{ msg.responseTimeMs }}ms
                                                </span>
                                            }
                                            <button
                                                class="copy-btn"
                                                (click)="copyMessage(msg.content)"
                                                pTooltip="Copy"
                                                tooltipPosition="top">
                                                <i class="pi pi-copy"></i>
                                            </button>
                                        </div>
                                    </div>

                                    <!-- Suggested questions (assistant only) -->
                                    @if (msg.role === 'assistant' && msg.suggestedQuestions && msg.suggestedQuestions.length > 0) {
                                        <div class="suggested-questions">
                                            <span class="suggested-label">
                                                <i class="pi pi-lightbulb"></i> Suggested questions:
                                            </span>
                                            <div class="suggested-chips">
                                                @for (q of msg.suggestedQuestions; track q) {
                                                    <button class="suggestion-chip" (click)="sendExampleQuestion(q)">
                                                        {{ q }}
                                                    </button>
                                                }
                                            </div>
                                        </div>
                                    }
                                }
                            </div>
                        </div>
                    }
                </div>
            }
        </div>

        <!-- ─── Input Area ─────────────────────────────────── -->
        <div class="chat-input-area">
            <div class="input-container">
                <textarea
                    #inputRef
                    pTextarea
                    class="chat-input"
                    [(ngModel)]="inputMessage"
                    placeholder="Ask about users, roles, menus... (Enter to send, Shift+Enter for new line)"
                    rows="1"
                    [disabled]="isLoading()"
                    (keydown)="onKeyDown($event)"
                    (input)="autoResize($event)"
                ></textarea>
                <div class="input-actions">
                    <button
                        class="p-button p-button-text p-button-sm char-count-btn"
                        [class.warn]="inputMessage.length > 800"
                        [disabled]="true">
                        <span>{{ inputMessage.length }}/1000</span>
                    </button>
                    <button
                        class="p-button send-btn"
                        [class.p-button-primary]="!isLoading()"
                        [class.p-button-secondary]="isLoading()"
                        (click)="sendMessage()"
                        [disabled]="!inputMessage.trim() || isLoading()"
                        pTooltip="Send message (Enter)"
                        tooltipPosition="top">
                        @if (isLoading()) {
                            <i class="pi pi-spinner pi-spin"></i>
                        } @else {
                            <i class="pi pi-send"></i>
                        }
                    </button>
                </div>
            </div>
            <p class="input-hint">
                <i class="pi pi-info-circle"></i>
                Answers are based on your system's knowledge base.
                @if (lastTokenCount() > 0) {
                    Last response used {{ lastTokenCount() }} tokens.
                }
            </p>
        </div>
    </main>
</div>
    `,
    styles: [`
/* ═══════════════════════════════════════════════════════════════
   LAYOUT
═══════════════════════════════════════════════════════════════ */
.ai-assistant-layout {
    display: flex;
    height: calc(100vh - 64px);
    background: var(--surface-ground);
    overflow: hidden;
    border-radius: var(--border-radius);
}

/* ═══════════════════════════════════════════════════════════════
   SIDEBAR
═══════════════════════════════════════════════════════════════ */
.ai-sidebar {
    width: 280px;
    min-width: 280px;
    background: var(--surface-card);
    border-right: 1px solid var(--surface-border);
    display: flex;
    flex-direction: column;
    transition: all 0.3s ease;
    overflow: hidden;
}

.ai-sidebar.collapsed {
    width: 52px;
    min-width: 52px;
}

.sidebar-header {
    display: flex;
    align-items: center;
    justify-content: space-between;
    padding: 1rem;
    border-bottom: 1px solid var(--surface-border);
    min-height: 60px;
}

.sidebar-title {
    font-size: 0.95rem;
    font-weight: 600;
    color: var(--text-color);
    margin: 0;
    display: flex;
    align-items: center;
    gap: 0.5rem;
    white-space: nowrap;
}

.sidebar-toggle {
    flex-shrink: 0;
    width: 32px;
    height: 32px;
    display: flex;
    align-items: center;
    justify-content: center;
    border-radius: 6px;
}

.new-chat-btn {
    margin: 0.75rem;
    width: calc(100% - 1.5rem);
    display: flex;
    align-items: center;
    gap: 0.5rem;
    justify-content: center;
    border-radius: 8px;
}

.session-list {
    flex: 1;
    overflow-y: auto;
    padding: 0.5rem;
}

.session-skeleton {
    margin-bottom: 0.5rem;
}

.no-sessions {
    text-align: center;
    padding: 2rem 1rem;
    color: var(--text-color-secondary);
}

.no-sessions i {
    font-size: 2rem;
    display: block;
    margin-bottom: 0.75rem;
    opacity: 0.5;
}

.no-sessions p {
    margin: 0.25rem 0;
    font-size: 0.9rem;
}

.no-sessions small {
    font-size: 0.8rem;
    opacity: 0.7;
}

.session-item {
    display: flex;
    align-items: center;
    justify-content: space-between;
    padding: 0.65rem 0.75rem;
    border-radius: 8px;
    cursor: pointer;
    transition: background 0.15s ease;
    margin-bottom: 2px;
    gap: 0.5rem;
}

.session-item:hover {
    background: var(--surface-hover);
}

.session-item.active {
    background: var(--primary-50, rgba(99, 102, 241, 0.08));
    border: 1px solid var(--primary-200, rgba(99, 102, 241, 0.2));
}

.session-item-content {
    flex: 1;
    min-width: 0;
}

.session-title {
    font-size: 0.85rem;
    font-weight: 500;
    color: var(--text-color);
    white-space: nowrap;
    overflow: hidden;
    text-overflow: ellipsis;
}

.session-meta {
    display: flex;
    align-items: center;
    gap: 0.5rem;
    margin-top: 2px;
}

.session-date {
    font-size: 0.75rem;
    color: var(--text-color-secondary);
}

.session-count {
    font-size: 0.75rem;
    color: var(--text-color-secondary);
    display: flex;
    align-items: center;
    gap: 2px;
}

.session-delete-btn {
    width: 28px;
    height: 28px;
    border: none;
    background: none;
    cursor: pointer;
    color: var(--text-color-secondary);
    display: flex;
    align-items: center;
    justify-content: center;
    border-radius: 4px;
    transition: all 0.15s ease;
    flex-shrink: 0;
    opacity: 0;
}

.session-item:hover .session-delete-btn {
    opacity: 1;
}

.session-delete-btn:hover {
    color: var(--red-500);
    background: var(--red-50);
}

.sidebar-footer {
    padding: 0.5rem;
}

.rebuild-btn {
    width: 100%;
    display: flex;
    align-items: center;
    gap: 0.5rem;
    font-size: 0.8rem;
    color: var(--text-color-secondary) !important;
}

/* ═══════════════════════════════════════════════════════════════
   MAIN CHAT AREA
═══════════════════════════════════════════════════════════════ */
.ai-chat-main {
    flex: 1;
    display: flex;
    flex-direction: column;
    min-width: 0;
    overflow: hidden;
}

.chat-header {
    display: flex;
    align-items: center;
    justify-content: space-between;
    padding: 0.875rem 1.25rem;
    border-bottom: 1px solid var(--surface-border);
    background: var(--surface-card);
    min-height: 60px;
}

.chat-header-left {
    display: flex;
    align-items: center;
    gap: 0.75rem;
}

.mobile-menu-btn {
    display: none;
}

.ai-icon {
    font-size: 1.5rem;
    color: var(--primary-500);
}

.chat-title {
    font-size: 1rem;
    font-weight: 600;
    color: var(--text-color);
    margin: 0;
}

.chat-subtitle {
    font-size: 0.75rem;
    color: var(--text-color-secondary);
    margin: 0;
}

/* ─── Messages area ─────────────────────────────────────────── */
.messages-area {
    flex: 1;
    overflow-y: auto;
    padding: 1.5rem 1rem;
    scroll-behavior: smooth;
}

.messages-loading {
    display: flex;
    flex-direction: column;
    gap: 1rem;
    padding: 1rem;
}

.message-skeleton {
    display: flex;
    justify-content: flex-start;
}

.message-skeleton.user-skeleton {
    justify-content: flex-end;
}

/* ─── Welcome screen ────────────────────────────────────────── */
.welcome-screen {
    display: flex;
    flex-direction: column;
    align-items: center;
    justify-content: center;
    height: 100%;
    text-align: center;
    padding: 2rem;
    max-width: 600px;
    margin: 0 auto;
}

.welcome-icon {
    width: 80px;
    height: 80px;
    border-radius: 50%;
    background: linear-gradient(135deg, var(--primary-500), var(--purple-500));
    display: flex;
    align-items: center;
    justify-content: center;
    margin-bottom: 1.5rem;
    box-shadow: 0 8px 32px rgba(99, 102, 241, 0.25);
}

.welcome-icon i {
    font-size: 2rem;
    color: white;
}

.welcome-screen h2 {
    font-size: 1.6rem;
    font-weight: 700;
    color: var(--text-color);
    margin: 0 0 0.75rem;
}

.welcome-desc {
    font-size: 1rem;
    color: var(--text-color-secondary);
    line-height: 1.6;
    margin: 0 0 0.5rem;
}

.welcome-lang {
    font-size: 0.875rem;
    color: var(--text-color-secondary);
    margin: 0.25rem 0 1.5rem;
}

.example-questions {
    display: flex;
    flex-direction: column;
    gap: 0.5rem;
    width: 100%;
    max-width: 500px;
}

.example-chip {
    display: flex;
    align-items: center;
    gap: 0.5rem;
    padding: 0.65rem 1rem;
    border: 1px solid var(--surface-border);
    border-radius: 10px;
    background: var(--surface-card);
    cursor: pointer;
    text-align: left;
    font-size: 0.875rem;
    color: var(--text-color);
    transition: all 0.2s ease;
}

.example-chip:hover {
    border-color: var(--primary-300);
    background: var(--primary-50, rgba(99, 102, 241, 0.06));
    color: var(--primary-700);
}

.example-chip i {
    font-size: 0.8rem;
    opacity: 0.6;
}

/* ─── Message bubbles ───────────────────────────────────────── */
.message-list {
    display: flex;
    flex-direction: column;
    gap: 1.5rem;
    max-width: 900px;
    margin: 0 auto;
}

.message-row {
    display: flex;
    gap: 0.875rem;
    align-items: flex-start;
}

.user-row {
    flex-direction: row-reverse;
}

.message-avatar {
    width: 36px;
    height: 36px;
    border-radius: 50%;
    display: flex;
    align-items: center;
    justify-content: center;
    flex-shrink: 0;
    font-weight: 600;
    font-size: 0.875rem;
}

.user-avatar {
    background: linear-gradient(135deg, var(--primary-500), var(--purple-500));
    color: white;
}

.ai-avatar {
    background: linear-gradient(135deg, var(--green-500), var(--teal-500));
    color: white;
}

.message-bubble-wrap {
    flex: 1;
    min-width: 0;
    max-width: 78%;
}

.user-row .message-bubble-wrap {
    display: flex;
    flex-direction: column;
    align-items: flex-end;
}

.message-bubble {
    border-radius: 16px;
    padding: 0.875rem 1rem;
    line-height: 1.6;
    word-break: break-word;
}

.user-bubble {
    background: linear-gradient(135deg, var(--primary-500), var(--primary-600));
    color: white;
    border-bottom-right-radius: 4px;
}

.ai-bubble {
    background: var(--surface-card);
    border: 1px solid var(--surface-border);
    color: var(--text-color);
    border-bottom-left-radius: 4px;
}

/* ─── Typing indicator ──────────────────────────────────────── */
.typing-bubble {
    background: var(--surface-card);
    border: 1px solid var(--surface-border);
    width: 70px;
    padding: 1rem 1.25rem;
}

.typing-dots {
    display: flex;
    align-items: center;
    gap: 4px;
}

.typing-dots span {
    width: 8px;
    height: 8px;
    border-radius: 50%;
    background: var(--text-color-secondary);
    animation: typing 1.2s infinite;
}

.typing-dots span:nth-child(2) { animation-delay: 0.2s; }
.typing-dots span:nth-child(3) { animation-delay: 0.4s; }

@keyframes typing {
    0%, 80%, 100% { transform: scale(1); opacity: 0.4; }
    40% { transform: scale(1.2); opacity: 1; }
}

/* ─── Message content ───────────────────────────────────────── */
.message-content {
    font-size: 0.9rem;
}

.message-content :global(p) { margin: 0.5rem 0; }
.message-content :global(p:first-child) { margin-top: 0; }
.message-content :global(p:last-child) { margin-bottom: 0; }
.message-content :global(ul), .message-content :global(ol) {
    padding-left: 1.25rem;
    margin: 0.5rem 0;
}
.message-content :global(code) {
    background: rgba(0,0,0,0.08);
    padding: 0.1rem 0.3rem;
    border-radius: 4px;
    font-family: monospace;
    font-size: 0.85em;
}
.user-bubble .message-content :global(code) {
    background: rgba(255,255,255,0.2);
}
.message-content :global(pre) {
    background: var(--surface-ground);
    border: 1px solid var(--surface-border);
    border-radius: 8px;
    padding: 1rem;
    overflow-x: auto;
    margin: 0.75rem 0;
}
.message-content :global(pre code) {
    background: none;
    padding: 0;
}
.message-content :global(strong) { font-weight: 600; }

/* ─── Message footer ────────────────────────────────────────── */
.message-footer {
    display: flex;
    align-items: center;
    gap: 0.5rem;
    margin-top: 0.5rem;
    padding-top: 0.5rem;
    border-top: 1px solid rgba(0,0,0,0.06);
}

.user-bubble .message-footer {
    border-top-color: rgba(255,255,255,0.2);
}

.message-time {
    font-size: 0.72rem;
    opacity: 0.65;
    flex: 1;
}

.response-time {
    font-size: 0.72rem;
    opacity: 0.65;
    display: flex;
    align-items: center;
    gap: 2px;
}

.copy-btn {
    border: none;
    background: none;
    cursor: pointer;
    color: inherit;
    opacity: 0.5;
    padding: 2px 4px;
    border-radius: 4px;
    font-size: 0.75rem;
    transition: opacity 0.2s;
}

.copy-btn:hover {
    opacity: 1;
    background: rgba(0,0,0,0.08);
}

/* ─── Suggested questions ───────────────────────────────────── */
.suggested-questions {
    margin-top: 0.75rem;
}

.suggested-label {
    font-size: 0.78rem;
    color: var(--text-color-secondary);
    display: flex;
    align-items: center;
    gap: 0.25rem;
    margin-bottom: 0.5rem;
}

.suggested-chips {
    display: flex;
    flex-wrap: wrap;
    gap: 0.5rem;
}

.suggestion-chip {
    font-size: 0.8rem;
    padding: 0.35rem 0.75rem;
    border: 1px solid var(--primary-200, rgba(99, 102, 241, 0.3));
    border-radius: 20px;
    background: var(--primary-50, rgba(99, 102, 241, 0.06));
    color: var(--primary-700, #4338ca);
    cursor: pointer;
    transition: all 0.15s ease;
}

.suggestion-chip:hover {
    background: var(--primary-100, rgba(99, 102, 241, 0.12));
    border-color: var(--primary-400);
}

/* ═══════════════════════════════════════════════════════════════
   INPUT AREA
═══════════════════════════════════════════════════════════════ */
.chat-input-area {
    padding: 1rem 1.25rem;
    border-top: 1px solid var(--surface-border);
    background: var(--surface-card);
}

.input-container {
    display: flex;
    align-items: flex-end;
    gap: 0.5rem;
    background: var(--surface-ground);
    border: 1px solid var(--surface-border);
    border-radius: 12px;
    padding: 0.5rem 0.5rem 0.5rem 1rem;
    transition: border-color 0.2s;
}

.input-container:focus-within {
    border-color: var(--primary-400);
    box-shadow: 0 0 0 2px var(--primary-100, rgba(99, 102, 241, 0.1));
}

.chat-input {
    flex: 1;
    border: none;
    background: transparent;
    outline: none;
    resize: none;
    font-size: 0.9rem;
    line-height: 1.5;
    max-height: 160px;
    min-height: 36px;
    color: var(--text-color);
    font-family: inherit;
}

.chat-input::placeholder {
    color: var(--text-color-secondary);
}

.input-actions {
    display: flex;
    align-items: center;
    gap: 0.25rem;
    flex-shrink: 0;
}

.char-count-btn {
    font-size: 0.75rem !important;
    color: var(--text-color-secondary) !important;
    opacity: 0.8;
    cursor: default !important;
}

.char-count-btn.warn {
    color: var(--orange-500) !important;
}

.send-btn {
    width: 38px;
    height: 38px;
    border-radius: 8px !important;
    display: flex;
    align-items: center;
    justify-content: center;
    flex-shrink: 0;
}

.input-hint {
    font-size: 0.75rem;
    color: var(--text-color-secondary);
    margin: 0.5rem 0 0;
    display: flex;
    align-items: center;
    gap: 0.25rem;
}

/* ═══════════════════════════════════════════════════════════════
   RESPONSIVE
═══════════════════════════════════════════════════════════════ */
@media (max-width: 768px) {
    .ai-sidebar {
        position: absolute;
        left: 0;
        top: 0;
        bottom: 0;
        z-index: 100;
        box-shadow: 4px 0 20px rgba(0,0,0,0.15);
    }

    .ai-sidebar.collapsed {
        left: -280px;
        width: 280px;
        min-width: 280px;
    }

    .mobile-menu-btn {
        display: flex !important;
    }
}
    `]
})
export class KnowledgeAssistantComponent implements OnInit, AfterViewChecked {
    @ViewChild('messagesContainer') private messagesContainer!: ElementRef<HTMLDivElement>;
    @ViewChild('inputRef') private inputRef!: ElementRef<HTMLTextAreaElement>;

    private aiSvc = inject(AiAssistantService);
    private authSvc = inject(AuthService);
    private confirmSvc = inject(ConfirmationService);
    private msgSvc = inject(MessageService);

    // ─── State signals ────────────────────────────────────────────────────────
    sessions = signal<ChatSessionSummaryDto[]>([]);
    messages = signal<UiChatMessage[]>([]);
    currentSessionId = signal<number | null>(null);
    currentSessionTitle = signal<string>('');
    sidebarCollapsed = signal(false);
    sessionsLoading = signal(true);
    messagesLoading = signal(false);
    isLoading = signal(false);
    rebuilding = signal(false);
    lastTokenCount = signal(0);

    inputMessage = '';

    // Computed
    userInitial = computed(() => {
        const user = this.authSvc.currentUser();
        return user?.username?.charAt(0).toUpperCase() ?? 'U';
    });

    canRebuild = computed(() => {
        return this.authSvc.hasPermission('/ai', 'UPDATE');
    });

    readonly exampleQuestions = [
        'Who are the active users in the system?',
        'What roles are available and their hierarchy?',
        'সিস্টেমে কোন কোন মেনু আছে?',
        'Which users have the SuperAdmin role?',
        'What are the available menu categories?'
    ];

    private shouldScrollToBottom = false;

    constructor() {
        // Auto-scroll when messages change
        effect(() => {
            const msgs = this.messages();
            if (msgs.length > 0) {
                this.shouldScrollToBottom = true;
            }
        });
    }

    ngOnInit(): void {
        this.loadSessions();
    }

    ngAfterViewChecked(): void {
        if (this.shouldScrollToBottom) {
            this.scrollToBottom();
            this.shouldScrollToBottom = false;
        }
    }

    // ─── Session Management ───────────────────────────────────────────────────

    loadSessions(): void {
        this.sessionsLoading.set(true);
        this.aiSvc.getSessions().subscribe({
            next: res => {
                if (res.success) this.sessions.set(res.data ?? []);
                this.sessionsLoading.set(false);
            },
            error: () => {
                this.sessionsLoading.set(false);
            }
        });
    }

    loadSession(sessionId: number): void {
        if (this.currentSessionId() === sessionId) return;

        this.messagesLoading.set(true);
        this.currentSessionId.set(sessionId);

        this.aiSvc.getSession(sessionId).subscribe({
            next: res => {
                if (res.success && res.data) {
                    this.currentSessionTitle.set(res.data.title);
                    const msgs: UiChatMessage[] = res.data.messages.map(m => ({
                        id: m.id,
                        role: m.role,
                        content: m.content,
                        createdAt: new Date(m.createdAt),
                        responseTimeMs: m.responseTimeMs,
                        suggestedQuestions: []
                    }));
                    this.messages.set(msgs);
                }
                this.messagesLoading.set(false);
            },
            error: () => {
                this.messagesLoading.set(false);
                this.showError('Failed to load session');
            }
        });
    }

    startNewChat(): void {
        this.currentSessionId.set(null);
        this.currentSessionTitle.set('');
        this.messages.set([]);
        this.lastTokenCount.set(0);
        this.inputMessage = '';
    }

    confirmDeleteSession(session: ChatSessionSummaryDto): void {
        this.confirmSvc.confirm({
            message: `Delete "${session.title}"?`,
            header: 'Delete Conversation',
            icon: 'pi pi-trash',
            acceptLabel: 'Delete',
            rejectLabel: 'Cancel',
            acceptButtonStyleClass: 'p-button-danger',
            accept: () => this.deleteSession(session.id)
        });
    }

    deleteSession(sessionId: number): void {
        this.aiSvc.deleteSession(sessionId).subscribe({
            next: res => {
                if (res.success) {
                    this.sessions.update(s => s.filter(x => x.id !== sessionId));
                    if (this.currentSessionId() === sessionId) {
                        this.startNewChat();
                    }
                    this.showSuccess('Session deleted');
                }
            },
            error: () => this.showError('Failed to delete session')
        });
    }

    // ─── Messaging ────────────────────────────────────────────────────────────

    sendExampleQuestion(question: string): void {
        this.inputMessage = question;
        this.sendMessage();
    }

    sendMessage(): void {
        const message = this.inputMessage.trim();
        if (!message || this.isLoading()) return;

        // Add user message to UI immediately
        const userMsg: UiChatMessage = {
            id: Date.now(),
            role: 'user',
            content: message,
            createdAt: new Date(),
            responseTimeMs: null
        };
        this.messages.update(m => [...m, userMsg]);

        // Add typing indicator
        const typingMsg: UiChatMessage = {
            id: Date.now() + 1,
            role: 'assistant',
            content: '',
            createdAt: new Date(),
            responseTimeMs: null,
            isTyping: true
        };
        this.messages.update(m => [...m, typingMsg]);

        this.inputMessage = '';
        this.isLoading.set(true);
        this.resetTextareaHeight();

        this.aiSvc.chat({
            sessionId: this.currentSessionId(),
            message
        }).subscribe({
            next: res => {
                // Remove typing indicator
                this.messages.update(m => m.filter(x => !x.isTyping));

                if (res.success && res.data) {
                    const aiMsg: UiChatMessage = {
                        id: Date.now(),
                        role: 'assistant',
                        content: res.data.message,
                        createdAt: new Date(),
                        responseTimeMs: res.data.responseTimeMs,
                        suggestedQuestions: res.data.suggestedQuestions
                    };
                    this.messages.update(m => [...m, aiMsg]);

                    // Update session context
                    this.currentSessionId.set(res.data.sessionId);
                    this.currentSessionTitle.set(res.data.sessionTitle);
                    this.lastTokenCount.set(res.data.tokensUsed);

                    // Update or add session in sidebar
                    this.updateSessionInSidebar(res.data.sessionId, res.data.sessionTitle);
                }
                this.isLoading.set(false);
                this.inputRef?.nativeElement.focus();
            },
            error: () => {
                this.messages.update(m => m.filter(x => !x.isTyping));
                const errMsg: UiChatMessage = {
                    id: Date.now(),
                    role: 'assistant',
                    content: 'Sorry, an error occurred. Please try again.',
                    createdAt: new Date(),
                    responseTimeMs: null
                };
                this.messages.update(m => [...m, errMsg]);
                this.isLoading.set(false);
                this.showError('Failed to send message');
            }
        });
    }

    private updateSessionInSidebar(sessionId: number, title: string): void {
        this.sessions.update(sessions => {
            const existing = sessions.find(s => s.id === sessionId);
            if (existing) {
                return sessions.map(s => s.id === sessionId
                    ? { ...s, title, lastMessageAt: new Date().toISOString(), messageCount: s.messageCount + 2 }
                    : s
                );
            } else {
                const newSession: ChatSessionSummaryDto = {
                    id: sessionId,
                    title,
                    lastMessageAt: new Date().toISOString(),
                    messageCount: 2
                };
                return [newSession, ...sessions];
            }
        });
    }

    // ─── Admin Actions ────────────────────────────────────────────────────────

    rebuildVectors(): void {
        this.rebuilding.set(true);
        this.aiSvc.rebuildVectors().subscribe({
            next: () => {
                this.rebuilding.set(false);
                this.showSuccess('Vector rebuild started in the background');
            },
            error: () => {
                this.rebuilding.set(false);
                this.showError('Failed to start rebuild');
            }
        });
    }

    // ─── UI Helpers ───────────────────────────────────────────────────────────

    toggleSidebar(): void {
        this.sidebarCollapsed.update(v => !v);
    }

    onKeyDown(event: KeyboardEvent): void {
        if (event.key === 'Enter' && !event.shiftKey) {
            event.preventDefault();
            this.sendMessage();
        }
    }

    autoResize(event: Event): void {
        const textarea = event.target as HTMLTextAreaElement;
        textarea.style.height = 'auto';
        textarea.style.height = Math.min(textarea.scrollHeight, 160) + 'px';
    }

    private resetTextareaHeight(): void {
        if (this.inputRef?.nativeElement) {
            this.inputRef.nativeElement.style.height = 'auto';
        }
    }

    copyMessage(content: string): void {
        navigator.clipboard.writeText(content).then(() => {
            this.showSuccess('Copied to clipboard');
        }).catch(() => {
            this.showError('Failed to copy');
        });
    }

    private scrollToBottom(): void {
        try {
            const el = this.messagesContainer?.nativeElement;
            if (el) el.scrollTop = el.scrollHeight;
        } catch { /* ignore */ }
    }

    formatDate(dateStr: string): string {
        const date = new Date(dateStr);
        const now = new Date();
        const diff = now.getTime() - date.getTime();
        const days = Math.floor(diff / (1000 * 60 * 60 * 24));

        if (days === 0) {
            return date.toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' });
        } else if (days === 1) {
            return 'Yesterday';
        } else if (days < 7) {
            return date.toLocaleDateString([], { weekday: 'short' });
        } else {
            return date.toLocaleDateString([], { month: 'short', day: 'numeric' });
        }
    }

    formatTime(date: Date): string {
        return date.toLocaleTimeString([], { hour: '2-digit', minute: '2-digit' });
    }

    /**
     * Minimal markdown-to-HTML converter.
     * Handles: bold, italic, code, pre/code blocks, bullet lists, line breaks.
     * Content is sanitized by stripping script tags.
     */
    formatMessage(content: string): string {
        if (!content) return '';

        // Sanitize: remove script tags
        let html = content
            .replace(/<script[^>]*>[\s\S]*?<\/script>/gi, '')
            .replace(/<script\b[^<]*(?:(?!<\/script>)<[^<]*)*<\/script>/gi, '');

        // Code blocks (```) - BEFORE inline code to avoid conflicts
        html = html.replace(/```(\w*)\n([\s\S]*?)```/g, (_, lang, code) =>
            `<pre><code class="language-${lang}">${escapeHtml(code.trim())}</code></pre>`
        );

        // Inline code
        html = html.replace(/`([^`]+)`/g, '<code>$1</code>');

        // Bold **text** or __text__
        html = html.replace(/\*\*([^*]+)\*\*/g, '<strong>$1</strong>');
        html = html.replace(/__([^_]+)__/g, '<strong>$1</strong>');

        // Italic *text* or _text_
        html = html.replace(/\*([^*]+)\*/g, '<em>$1</em>');
        html = html.replace(/_([^_]+)_/g, '<em>$1</em>');

        // Bullet lists (- item or * item)
        const lines = html.split('\n');
        const result: string[] = [];
        let inList = false;

        for (const line of lines) {
            const listMatch = line.match(/^[\-\*]\s+(.+)/);
            if (listMatch) {
                if (!inList) { result.push('<ul>'); inList = true; }
                result.push(`<li>${listMatch[1]}</li>`);
            } else {
                if (inList) { result.push('</ul>'); inList = false; }
                if (line.trim() === '') {
                    result.push('<br>');
                } else {
                    result.push(`<p>${line}</p>`);
                }
            }
        }
        if (inList) result.push('</ul>');

        return result.join('');
    }

    private showSuccess(msg: string): void {
        this.msgSvc.add({ severity: 'success', summary: 'Success', detail: msg, life: 3000 });
    }

    private showError(msg: string): void {
        this.msgSvc.add({ severity: 'error', summary: 'Error', detail: msg, life: 4000 });
    }
}

function escapeHtml(text: string): string {
    return text
        .replace(/&/g, '&amp;')
        .replace(/</g, '&lt;')
        .replace(/>/g, '&gt;')
        .replace(/"/g, '&quot;');
}
