import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { ApiResponse } from '@/app/core/models/api-response.model';
import { EmailTemplateDto, UpsertEmailTemplateDto, SendTestEmailDto } from '../models/email-template.models';

@Injectable({ providedIn: 'root' })
export class EmailTemplateService {
    private http = inject(HttpClient);
    private base = `${environment.apiBaseUrl}/email-template`;

    getAll(): Observable<ApiResponse<EmailTemplateDto[]>> {
        return this.http.get<ApiResponse<EmailTemplateDto[]>>(this.base);
    }

    getByName(name: string): Observable<ApiResponse<EmailTemplateDto>> {
        return this.http.get<ApiResponse<EmailTemplateDto>>(`${this.base}/${name}`);
    }

    upsert(dto: UpsertEmailTemplateDto): Observable<ApiResponse<boolean>> {
        return this.http.post<ApiResponse<boolean>>(this.base, dto);
    }

    reset(name: string): Observable<ApiResponse<EmailTemplateDto>> {
        return this.http.post<ApiResponse<EmailTemplateDto>>(`${this.base}/reset/${name}`, {});
    }

    sendTest(dto: SendTestEmailDto): Observable<ApiResponse<boolean>> {
        return this.http.post<ApiResponse<boolean>>(`${this.base}/send-test`, dto);
    }
}
