// ============================================================
// journal-entry.service.ts – HTTP calls to JournalEntryController
// ============================================================
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { API } from '@/app/core/constants/api-endpoints';
import { ApiResponse, PagedResult } from '@/app/core/models/api-response.model';
import { JournalEntryDto, CreateJournalEntryDto, JournalEntryFilterDto, TrialBalanceDto } from '../models/journal-entry.models';

@Injectable({ providedIn: 'root' })
export class JournalEntryService {
    private http = inject(HttpClient);
    private base = environment.apiBaseUrl;

    getById(id: number): Observable<ApiResponse<JournalEntryDto>> {
        return this.http.get<ApiResponse<JournalEntryDto>>(`${this.base}${API.JOURNAL_ENTRIES.BY_ID(id)}`);
    }

    getPaged(filter: JournalEntryFilterDto): Observable<ApiResponse<PagedResult<JournalEntryDto>>> {
        return this.http.post<ApiResponse<PagedResult<JournalEntryDto>>>(`${this.base}${API.JOURNAL_ENTRIES.PAGED}`, filter);
    }

    create(dto: CreateJournalEntryDto): Observable<ApiResponse<JournalEntryDto>> {
        return this.http.post<ApiResponse<JournalEntryDto>>(`${this.base}${API.JOURNAL_ENTRIES.BASE}`, dto);
    }

    getTrialBalance(): Observable<ApiResponse<TrialBalanceDto>> {
        return this.http.get<ApiResponse<TrialBalanceDto>>(`${this.base}${API.JOURNAL_ENTRIES.TRIAL_BALANCE}`);
    }
}
