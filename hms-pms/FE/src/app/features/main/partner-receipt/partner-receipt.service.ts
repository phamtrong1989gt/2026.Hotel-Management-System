// partner-receipt.service.ts — gọi các endpoint của `api/main/PartnerReceipt` (api.yaml). Lệnh ghi qua mutation pipe (KHÔNG retry — mất phản hồi xử lý bằng RequestId);
// `count` (chip) và `exportRequest` (Excel) là của khung; KHÔNG create / edit / delete của khung (BE không có — R-08-11-8).
import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import type { StatusCountRow } from '@ui/status-chips';
import {
  CreatePayload, PartnerDebtItemDTO, PartnerDebtSummaryDTO, PartnerReceiptCreateContextDTO, PartnerReceiptDetailDTO, PartnerReceiptItemDTO, PartnerReceiptSaveResultDTO,
  PartnerReceivableLineDTO, ReversePayload,
} from './partner-receipt.model';

@Injectable()
export class PartnerReceiptService extends BaseCrudService<PartnerDebtItemDTO, CreatePayload> {
  constructor(http: HttpClient, appClientSettings: AppClientSettings, appCommon: AppCommonService) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/PartnerReceipt');
  }

  // ── Đọc ──
  /** M1 — số đối tác mỗi chip công nợ (Tất cả · Còn nợ · Hết nợ) theo bộ lọc đang áp (lớp nền đã bỏ tham số chip và phân trang). */
  count(params: Record<string, unknown> = {}): Observable<ApiResponseData<StatusCountRow[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<StatusCountRow[]>>(this.url + '/Count', this.appCommon.getHeaders(params)));
  }

  /** M2 — đầu hộp + KPI công nợ của một đối tác. */
  partnerDebt(partnerId: number): Observable<ApiResponseData<PartnerDebtSummaryDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<PartnerDebtSummaryDTO>>(`${this.url}/GetPartnerDebt/${partnerId}`));
  }

  /** M2 tab «Giao dịch công nợ» (partnerId, onlyOutstanding, pageIndex, pageSize). */
  receivables(params: Record<string, unknown>): Observable<ApiResponseData<PartnerReceivableLineDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<PartnerReceivableLineDTO[]>>(this.url + '/SearchReceivables', this.appCommon.getHeaders(params)));
  }

  /** M2 tab «Phiếu thu» (partnerId, pageIndex, pageSize). */
  receipts(params: Record<string, unknown>): Observable<ApiResponseData<PartnerReceiptItemDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<PartnerReceiptItemDTO[]>>(this.url + '/SearchReceipts', this.appCommon.getHeaders(params)));
  }

  /** M6 — chi tiết một phiếu. */
  receipt(id: number): Observable<ApiResponseData<PartnerReceiptDetailDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<PartnerReceiptDetailDTO>>(`${this.url}/GetById/${id}`));
  }

  /** M3 — ngữ cảnh hộp lập phiếu. */
  createContext(partnerId: number): Observable<ApiResponseData<PartnerReceiptCreateContextDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<PartnerReceiptCreateContextDTO>>(`${this.url}/GetCreateContext/${partnerId}`));
  }

  // ── Ghi (mọi lệnh mang requestId + expectedDate) ──
  /** K20 Thu công nợ đối tác. */
  createReceipt(payload: CreatePayload): Observable<ApiResponseData<PartnerReceiptSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<PartnerReceiptSaveResultDTO>>(this.url + '/Create', payload));
  }

  /** K21 Đảo phiếu thu. */
  reverseReceipt(payload: ReversePayload): Observable<ApiResponseData<PartnerReceiptSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<PartnerReceiptSaveResultDTO>>(this.url + '/Reverse', payload));
  }
}
