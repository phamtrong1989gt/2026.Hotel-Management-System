// e-invoice.service.ts — extends BaseCrudService. baseUrl = serverAPI + /api/main/EInvoice (api.yaml baseRoute; 23 action — Controllers/EInvoiceController.cs).
// BaseCrudService cho sẵn searchPaged (GET SearchPaged — M1 / M6 / M8 theo `view`). KHÔNG create / edit / delete / import chuẩn (DEV CHỐT 6).
// Lệnh ĐỌC qua pipe mặc định; lệnh GHI qua mutation pipe (không retry — gửi lại an toàn nhờ RequestId). Xem trước nháp lấy NGUYÊN phản hồi (PDF hoặc JSON từ chối — RAW_ERROR).

import { Injectable } from '@angular/core';
import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { RAW_ERROR } from '@core/http/error.interceptor';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import { newIntentId } from '../../shared/request-intent.util';
import {
  CancelIssuedEInvoiceCommand, CancelSignedEInvoiceCommand, CreateEInvoiceDraftCommand, CreateEInvoiceRelationCommand, EditEInvoiceAdjustmentCommand, EditEInvoiceDraftCommand,
  EInvoiceBillDTO, EInvoiceBillInput, EInvoiceBuyerOptionDTO, EInvoiceContextDTO, EInvoiceDetailDTO, EInvoiceDraftPreviewDTO, EInvoiceIdCardDTO, EInvoiceIdCommand,
  EInvoiceIssueCommand, EInvoiceListItemDTO, EInvoiceTaxLookupResultDTO, EInvoiceValidationDTO, EInvoiceWriteResultDTO,
} from './e-invoice.model';

/** Một ô đếm chip (`StatusCountDTO<EInvoiceStatus>` của lõi). */
export interface EInvoiceCountRow { status: number | null; count: number; }

@Injectable()
export class EInvoiceService extends BaseCrudService<EInvoiceListItemDTO, never> {
  constructor(http: HttpClient, appClientSettings: AppClientSettings, appCommon: AppCommonService) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/EInvoice');
  }

  /** GET với tham số truy vấn qua pipe đọc. */
  private read<T>(endpoint: string, params?: Record<string, unknown>): Observable<ApiResponseData<T>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<T>>(this.url + endpoint, params ? this.appCommon.getHeaders(params) : undefined));
  }

  /** POST lệnh ghi qua mutation pipe (không retry). */
  private send<T>(endpoint: string, body: unknown): Observable<ApiResponseData<T>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<T>>(this.url + endpoint, body));
  }

  /** Chip trạng thái (GET /Count, Index). */
  count(params: Record<string, unknown> = {}): Observable<ApiResponseData<EInvoiceCountRow[]>> { return this.read('/Count', params); }

  /** Ngữ cảnh màn (GET /GetContext, Index). */
  context(): Observable<ApiResponseData<EInvoiceContextDTO>> { return this.read('/GetContext'); }

  /** Bill M2 / M3 / bill điều chỉnh (GET /SearchBills, Index). */
  searchBills(params: Record<string, unknown>): Observable<ApiResponseData<EInvoiceBillDTO[]>> { return this.read('/SearchBills', params); }

  /** Dựng thử nháp (POST /PrepareDraft, CreateDraft — CHỈ ĐỌC). */
  prepareDraft(bills: EInvoiceBillInput[], linesMerged: boolean, roomNightsGrouped: boolean, editingInvoiceId: number | null): Observable<ApiResponseData<EInvoiceDraftPreviewDTO>> {
    return this.applyDefaultPipe(this.http.post<ApiResponseData<EInvoiceDraftPreviewDTO>>(this.url + '/PrepareDraft', { bills, linesMerged, roomNightsGrouped, editingInvoiceId }));
  }

  /** Khách của các đơn (GET /SearchBuyers kind = 2, CreateDraft) — nút «Lấy từ khách của đơn»; khách gán đơn đứng đầu. */
  searchGuests(reservationIds: number[]): Observable<ApiResponseData<EInvoiceBuyerOptionDTO[]>> {
    return this.read('/SearchBuyers', { kind: 2, reservationIds: reservationIds.join(','), keyword: '' });
  }

  /**
   * Tra cứu mã số thuế qua các nguồn đã cấu hình (POST /LookupTaxCode, CreateDraft — decisions #41); máy chủ gọi, trình duyệt không gọi nguồn ngoài.
   * Mỗi lần gọi phát tới mười cuộc gọi ra ngoài nên đi qua pipe GHI (KHÔNG tự gọi lại khi lỗi mạng) — gọi lại là việc của người bấm.
   */
  lookupTaxCode(taxCode: string): Observable<ApiResponseData<EInvoiceTaxLookupResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<EInvoiceTaxLookupResultDTO>>(this.url + '/LookupTaxCode', { taxCode }));
  }

  /** Đường tìm người mua (GET /SearchBuyers, CreateDraft; kind 1 đối tác · 2 khách · keyword · reservationIds) — ô chọn gọi API của lõi tự gửi. */
  get searchBuyersUrl(): string { return this.url + '/SearchBuyers'; }

  /** Chi tiết (GET /GetById/{id}, Detail). */
  detail(id: number): Observable<ApiResponseData<EInvoiceDetailDTO>> { return this.read(`/GetById/${id}`); }

  /** Kiểm tra nháp (POST /Validate, CreateDraft — có ghi: xoá cờ Cần kiểm lại ⇒ kèm RequestId; mỗi lần bấm một mã mới). */
  validate(id: number): Observable<ApiResponseData<EInvoiceValidationDTO>> {
    return this.applyDefaultPipe(this.http.post<ApiResponseData<EInvoiceValidationDTO>>(this.url + '/Validate', { requestId: newIntentId(), id }));
  }

  /** Lấy số giấy tờ của khách (GET /LoadIdCard, CreateDraft). */
  loadIdCard(customerId: number): Observable<ApiResponseData<EInvoiceIdCardDTO>> { return this.read('/LoadIdCard', { customerId }); }

  /** Xem trước nháp (GET /PreviewDraft/{id}, CreateDraft): PDF hoặc JSON từ chối. */
  previewDraft(id: number): Observable<HttpResponse<Blob>> {
    return this.http.get(`${this.url}/PreviewDraft/${id}`, { responseType: 'blob', observe: 'response', context: new HttpContext().set(RAW_ERROR, true) });
  }

  /** K37 lập nháp. */
  createDraft(cmd: CreateEInvoiceDraftCommand): Observable<ApiResponseData<EInvoiceWriteResultDTO>> { return this.send('/CreateDraft', cmd); }
  /** Sửa nháp (thao tác con K37). */
  editDraft(cmd: EditEInvoiceDraftCommand): Observable<ApiResponseData<EInvoiceWriteResultDTO>> { return this.send('/EditDraft', cmd); }
  /** K38 xoá nháp (1…50 mã). */
  deleteDraft(cmd: { requestId: string; ids: number[] }): Observable<ApiResponseData<EInvoiceWriteResultDTO>> { return this.send('/DeleteDraft', cmd); }
  /** K39 ký. */
  sign(cmd: EInvoiceIdCommand): Observable<ApiResponseData<EInvoiceWriteResultDTO>> { return this.send('/Sign', cmd); }
  /** Ký và phát hành (OneStep). */
  signIssue(cmd: EInvoiceIdCommand): Observable<ApiResponseData<EInvoiceWriteResultDTO>> { return this.send('/SignIssue', cmd); }
  /** K40 phát hành / thử lại. */
  issue(cmd: EInvoiceIssueCommand): Observable<ApiResponseData<EInvoiceWriteResultDTO>> { return this.send('/Issue', cmd); }
  /** Đối soát. */
  reconcile(cmd: EInvoiceIdCommand): Observable<ApiResponseData<EInvoiceWriteResultDTO>> { return this.send('/Reconcile', cmd); }
  /** K41 huỷ hoá đơn đã ký. */
  cancelSigned(cmd: CancelSignedEInvoiceCommand): Observable<ApiResponseData<EInvoiceWriteResultDTO>> { return this.send('/CancelSigned', cmd); }
  /** K37 nháp điều chỉnh. */
  createAdjustment(cmd: CreateEInvoiceRelationCommand): Observable<ApiResponseData<EInvoiceWriteResultDTO>> { return this.send('/CreateAdjustment', cmd); }
  /** K37 nháp thay thế. */
  createReplacement(cmd: CreateEInvoiceRelationCommand): Observable<ApiResponseData<EInvoiceWriteResultDTO>> { return this.send('/CreateReplacement', cmd); }
  /** Sửa nháp điều chỉnh. */
  editAdjustment(cmd: EditEInvoiceAdjustmentCommand): Observable<ApiResponseData<EInvoiceWriteResultDTO>> { return this.send('/EditAdjustment', cmd); }
  /** K42 huỷ hoá đơn đã phát hành. */
  cancelIssued(cmd: CancelIssuedEInvoiceCommand): Observable<ApiResponseData<EInvoiceWriteResultDTO>> { return this.send('/CancelIssued', cmd); }
}
