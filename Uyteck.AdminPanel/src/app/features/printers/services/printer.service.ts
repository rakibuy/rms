// ============================================================
// printer.service.ts – HTTP calls to PrinterController
// ============================================================
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '@/environments/environment';
import { API } from '@/app/core/constants/api-endpoints';
import { ApiResponse, PagedResult } from '@/app/core/models/api-response.model';
import { PrinterDto, CreatePrinterDto, PrinterFilterDto } from '../models/printer.models';

@Injectable({ providedIn: 'root' })
export class PrinterService {
    private http = inject(HttpClient);
    private base = environment.apiBaseUrl;

    getById(id: number): Observable<ApiResponse<PrinterDto>> {
        return this.http.get<ApiResponse<PrinterDto>>(`${this.base}${API.PRINTERS.BY_ID(id)}`);
    }

    getPaged(filter: PrinterFilterDto): Observable<ApiResponse<PagedResult<PrinterDto>>> {
        return this.http.post<ApiResponse<PagedResult<PrinterDto>>>(`${this.base}${API.PRINTERS.PAGED}`, filter);
    }

    create(dto: CreatePrinterDto): Observable<ApiResponse<PrinterDto>> {
        return this.http.post<ApiResponse<PrinterDto>>(`${this.base}${API.PRINTERS.BASE}`, dto);
    }

    update(id: number, dto: CreatePrinterDto): Observable<ApiResponse<PrinterDto>> {
        return this.http.put<ApiResponse<PrinterDto>>(`${this.base}${API.PRINTERS.BY_ID(id)}`, dto);
    }

    delete(id: number): Observable<ApiResponse<boolean>> {
        return this.http.delete<ApiResponse<boolean>>(`${this.base}${API.PRINTERS.BY_ID(id)}`);
    }

    setDefault(id: number): Observable<ApiResponse<PrinterDto>> {
        return this.http.post<ApiResponse<PrinterDto>>(`${this.base}${API.PRINTERS.SET_DEFAULT(id)}`, {});
    }
}
