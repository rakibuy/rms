// ============================================================
// ai-assistant.service.ts – HTTP calls to KnowledgeAssistantController
// ============================================================
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { API } from '@/app/core/constants/api-endpoints';
import { ApiResponse } from '@/app/core/models/api-response.model';
import {
    ChatRequestDto,
    ChatResponseDto,
    ChatSessionDetailDto,
    ChatSessionSummaryDto,
    VectorRebuildResultDto
} from './ai-assistant.models';

@Injectable({ providedIn: 'root' })
export class AiAssistantService {
    private http = inject(HttpClient);
    private base = environment.apiBaseUrl;

    /**
     * Send a message and get an AI response.
     * Pass sessionId=null to start a new conversation.
     */
    chat(request: ChatRequestDto): Observable<ApiResponse<ChatResponseDto>> {
        return this.http.post<ApiResponse<ChatResponseDto>>(
            `${this.base}${API.AI.CHAT}`,
            request
        );
    }

    /**
     * Get all chat sessions for the current user (newest first).
     */
    getSessions(): Observable<ApiResponse<ChatSessionSummaryDto[]>> {
        return this.http.get<ApiResponse<ChatSessionSummaryDto[]>>(
            `${this.base}${API.AI.SESSIONS}`
        );
    }

    /**
     * Load full message history for a specific session.
     */
    getSession(id: number): Observable<ApiResponse<ChatSessionDetailDto>> {
        return this.http.get<ApiResponse<ChatSessionDetailDto>>(
            `${this.base}${API.AI.SESSION_BY_ID(id)}`
        );
    }

    /**
     * Delete a chat session.
     */
    deleteSession(id: number): Observable<ApiResponse<boolean>> {
        return this.http.delete<ApiResponse<boolean>>(
            `${this.base}${API.AI.SESSION_BY_ID(id)}`
        );
    }

    /**
     * Trigger a full rebuild of all vector embeddings (admin operation).
     */
    rebuildVectors(): Observable<ApiResponse<VectorRebuildResultDto>> {
        return this.http.post<ApiResponse<VectorRebuildResultDto>>(
            `${this.base}${API.AI.REBUILD}`,
            {}
        );
    }
}
