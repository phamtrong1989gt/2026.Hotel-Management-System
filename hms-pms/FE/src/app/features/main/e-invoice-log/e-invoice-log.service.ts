// e-invoice-log.service.ts — extends BaseCrudService. baseUrl = serverAPI + /api/main/EInvoiceLog (api.yaml; 7 action — Controllers/EInvoiceLogController.cs).
// BaseCrudService cho sẵn searchPaged (GET SearchPaged — M1). CHỈ ĐỌC: mọi lời gọi qua pipe đọc mặc định; KHÔNG create / edit / delete / export / import.

import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import {
  EInvoiceLockBillDTO, EInvoiceLogContextDTO, EInvoiceLogDetailDTO, EInvoiceLogListItemDTO, EInvoiceProviderLogListItemDTO, EInvoiceProviderPayloadDTO,
} from './e-invoice-log.model';

/** Một ô đếm chip (`StatusCountDTO<EInvoiceStatus>` của lõi). */
export interface EInvoiceLogCountRow { status: number | null; count: number; }

@Injectable()
export class EInvoiceLogService extends BaseCrudService<EInvoiceLogListItemDTO, never> {
  constructor(http: HttpClient, appClientSettings: AppClientSettings, appCommon: AppCommonService) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/EInvoiceLog');
  }

  /** GET với tham số truy vấn qua pipe đọc. */
  private read<T>(endpoint: string, params?: Record<string, unknown>): Observable<ApiResponseData<T>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<T>>(this.url + endpoint, params ? this.appCommon.getHeaders(params) : undefined));
  }

  /** Chip trạng thái — đếm theo khách sạn (GET /Count, Index — R-09-06-41). */
  count(): Observable<ApiResponseData<EInvoiceLogCountRow[]>> { return this.read('/Count'); }

  /** Ngữ cảnh màn (GET /GetContext, Index). */
  context(): Observable<ApiResponseData<EInvoiceLogContextDTO>> { return this.read('/GetContext'); }

  /** Chi tiết hoá đơn chỉ đọc (GET /GetById/{id}, Detail). */
  detail(id: number): Observable<ApiResponseData<EInvoiceLogDetailDTO>> { return this.read(`/GetById/${id}`); }

  /** Nhật ký nhà cung cấp (GET /LogSearchPaged, LogIndex). */
  logSearchPaged(params: Record<string, unknown>): Observable<ApiResponseData<EInvoiceProviderLogListItemDTO[]>> { return this.read('/LogSearchPaged', params); }

  /** Nội dung gửi và nhận (GET /ViewPayload/{id}, ViewPayload — máy chủ ghi adm.Log, no-store). */
  viewPayload(id: number): Observable<ApiResponseData<EInvoiceProviderPayloadDTO>> { return this.read(`/ViewPayload/${id}`); }

  /** Bill đã lập hoá đơn (GET /SearchLocks, Locks). */
  searchLocks(params: { bookingReference?: string | null; transactionId?: number | null }): Observable<ApiResponseData<EInvoiceLockBillDTO[]>> {
    const p: Record<string, unknown> = {};
    if (params.bookingReference) p['bookingReference'] = params.bookingReference;
    if (params.transactionId != null) p['transactionId'] = params.transactionId;
    return this.read('/SearchLocks', p);
  }
}
