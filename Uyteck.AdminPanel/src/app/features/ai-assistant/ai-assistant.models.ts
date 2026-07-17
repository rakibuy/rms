// ============================================================
// ai-assistant.models.ts – TypeScript interfaces for AI Knowledge Assistant
// Mirrors the backend KnowledgeAssistantDtos.cs
// ============================================================

export interface ChatRequestDto {
    sessionId: number | null;
    message: string;
}

export interface ChatResponseDto {
    sessionId: number;
    sessionTitle: string;
    message: string;
    suggestedQuestions: string[];
    tokensUsed: number;
    responseTimeMs: number;
}

export interface ChatSessionSummaryDto {
    id: number;
    title: string;
    lastMessageAt: string;
    messageCount: number;
}

export interface ChatSessionDetailDto {
    id: number;
    title: string;
    messages: ChatMessageDto[];
}

export interface ChatMessageDto {
    id: number;
    role: 'user' | 'assistant';
    content: string;
    createdAt: string;
    responseTimeMs: number | null;
}

export interface VectorRebuildResultDto {
    processed: number;
    failed: number;
    message: string;
}

// ─── UI-only models ───────────────────────────────────────────────────────────

export interface UiChatMessage {
    id: number;
    role: 'user' | 'assistant';
    content: string;
    createdAt: Date;
    responseTimeMs: number | null;
    /** For assistant messages only — AI-generated follow-up suggestions */
    suggestedQuestions?: string[];
    /** Whether this is the "typing..." placeholder */
    isTyping?: boolean;
}
