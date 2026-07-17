import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { ApiResponse } from '@/app/core/models/api-response.model';
import { SendWhatsAppDto, SendBulkWhatsAppDto, WhatsAppSendResult, WhatsAppStatusDto } from '../models/whatsapp.models';

@Injectable({ providedIn: 'root' })
export class WhatsAppService {
    private http = inject(HttpClient);
    private base = `${environment.apiBaseUrl}/whatsapp`;

    getStatus(): Observable<ApiResponse<WhatsAppStatusDto>> {
        return this.http.get<ApiResponse<WhatsAppStatusDto>>(`${this.base}/status`);
    }

    send(dto: SendWhatsAppDto): Observable<ApiResponse<WhatsAppSendResult>> {
        return this.http.post<ApiResponse<WhatsAppSendResult>>(`${this.base}/send`, dto);
    }

    sendBulk(dto: SendBulkWhatsAppDto): Observable<ApiResponse<WhatsAppSendResult[]>> {
        return this.http.post<ApiResponse<WhatsAppSendResult[]>>(`${this.base}/send-bulk`, dto);
    }
}
