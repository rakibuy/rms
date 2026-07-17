import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { ApiResponse } from '@/app/core/models/api-response.model';
import { SendSmsDto, SendBulkSmsDto, SmsSendResult, SmsStatusDto } from '../models/sms.models';

@Injectable({ providedIn: 'root' })
export class SmsService {
    private http = inject(HttpClient);
    private base = `${environment.apiBaseUrl}/sms`;

    getStatus(): Observable<ApiResponse<SmsStatusDto>> {
        return this.http.get<ApiResponse<SmsStatusDto>>(`${this.base}/status`);
    }

    send(dto: SendSmsDto): Observable<ApiResponse<SmsSendResult>> {
        return this.http.post<ApiResponse<SmsSendResult>>(`${this.base}/send`, dto);
    }

    sendBulk(dto: SendBulkSmsDto): Observable<ApiResponse<SmsSendResult[]>> {
        return this.http.post<ApiResponse<SmsSendResult[]>>(`${this.base}/send-bulk`, dto);
    }
}
