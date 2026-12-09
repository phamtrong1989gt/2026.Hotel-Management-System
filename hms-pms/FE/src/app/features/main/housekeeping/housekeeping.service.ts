// housekeeping.service.ts — extends BaseCrudService. baseUrl = serverAPI + feDomain.apiPrefix (/api/main) + '/Housekeeping' (api.yaml baseRoute api/main/Housekeeping).
// BaseCrudService CHO SẴN searchPaged · getById — KHÔNG override. Module KHÔNG có Create / Edit / Delete / Export / Import (R-05-03-3, A-117 mục 5): chỉ thêm endpoint riêng của api.yaml mà màn gọi.
// Đọc (Index) ⇒ pipe mặc định; ghi (Update — K65) ⇒ mutation pipe (KHÔNG thử lại tự động: lệnh lô có RequestId, lệnh một phòng chống gửi lặp bằng NO_CHANGE — R-05-03-9, -23).
// Ba lệnh LÔ giữ nguyên lỗi HTTP (RAW_ERROR): máy chủ TỪ CHỐI rõ ⇒ phong bì `status: false` kèm câu lý do; mất phản hồi / 5xx ⇒ vẫn là lỗi (chưa rõ kết quả — R-05-03-20). Dùng chung cho Buồng phòng và Sơ đồ phòng.
// THEO KHÁCH SẠN (H1, A-83): KHÔNG tham số HotelId — khách sạn do máy chủ suy từ vai trò đang dùng.

import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpContext, HttpErrorResponse } from '@angular/common/http';
import { Observable, catchError, of, throwError } from 'rxjs';
import { TranslateService } from '@ngx-translate/core';
import { INLINE_FORBIDDEN_CODES, RAW_ERROR } from '@core/http/error.interceptor';
import { badRequestText, httpErrorTranslator } from '@core/http/http-error-text';
import { inlineForbiddenNotice } from '@core/http/inline-forbidden';
import { sessionErrorCode } from '@core/services/token-refresh.service';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import type { StatusCountRow } from '@ui/status-chips';
import {
  HousekeepingBatchCommand, HousekeepingBatchResultDTO, HousekeepingBatchResumeCommand, HousekeepingBatchRetryCommand, HousekeepingContextDTO,
  HousekeepingQuickUpdateCommand, HousekeepingRoomDTO, HousekeepingSelectAllDTO, HousekeepingUpdateCommand, HousekeepingUpdateResultDTO,
} from './housekeeping.model';
import { refusedStatus } from './housekeeping.util';

@Injectable()
export class HousekeepingService extends BaseCrudService<HousekeepingRoomDTO, HousekeepingUpdateCommand> {
  /** Bảng câu 403 theo phạm vi dữ liệu của lõi: lỗi lấy nguyên thì lõi không toast, service phải tự dùng câu đó. */
  private readonly inlineForbidden = inject(INLINE_FORBIDDEN_CODES);

  constructor(
    http: HttpClient,
    appClientSettings: AppClientSettings,
    appCommon: AppCommonService,
    private readonly translate: TranslateService,
  ) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/Housekeeping');
  }

  /** Đếm cho hàng chip Buồng phòng (GET /Count, quyền Index). Tham số: bộ lọc đang áp (lớp nền đã bỏ cột chip). Trả về: phong bì `{ status, count }[]` (BuildAllValues). */
  count(params: Record<string, unknown> = {}): Observable<ApiResponseData<StatusCountRow[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<StatusCountRow[]>>(this.url + '/Count', this.appCommon.getHeaders(params)));
  }

  /** Ngày hệ thống + CF-10 + CF-11 cho hộp lô M3 / M4 (GET /GetContext, quyền Index). */
  getContext(): Observable<ApiResponseData<HousekeepingContextDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<HousekeepingContextDTO>>(this.url + '/GetContext'));
  }

  /** «Chọn tất cả theo bộ lọc» (GET /SelectAll, quyền Index; R-05-03-16): Id + mã + trạng thái đang lưu của phòng khớp bộ lọc (tối đa 1000, kèm cờ «bị cắt»). Tham số: bộ lọc đang áp của lưới. */
  selectAll(params: Record<string, unknown> = {}): Observable<ApiResponseData<HousekeepingSelectAllDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<HousekeepingSelectAllDTO>>(this.url + '/SelectAll', this.appCommon.getHeaders(params)));
  }

  /** Bảng kết quả gộp của một ý định lô (GET /GetBatch, quyền Index). Tham số: mã ý định gốc. */
  getBatch(requestId: string): Observable<ApiResponseData<HousekeepingBatchResultDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<HousekeepingBatchResultDTO>>(this.url + '/GetBatch', this.appCommon.getHeaders({ requestId })));
  }

  /**
   * Đọc lại bảng kết quả khi người dùng bấm «Tải lại kết quả» của hộp lô (GET /GetBatch, quyền Index): lỗi HTTP NGUYÊN (RAW_ERROR) như ba lệnh lô — RAW_ERROR chỉ tắt toast chung của lõi cho 0 / 400 / 404 / 413 / 429 / 503 và trả nguyên lỗi cho người gọi;
   * nhánh 500 của error.interceptor KHÔNG xét RAW_ERROR (vẫn chuyển sang trang /error — việc của lõi, không đổi ở đây); máy chủ TỪ CHỐI rõ (4xx trừ 408) ⇒ phong bì `status: false` kèm lý do, mất mạng / 5xx ⇒ ném lỗi (chưa đọc được). `getBatch` giữ nguyên cho Sơ đồ phòng.
   */
  reloadBatch(requestId: string): Observable<ApiResponseData<HousekeepingBatchResultDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<HousekeepingBatchResultDTO>>(this.url + '/GetBatch', { ...this.appCommon.getHeaders({ requestId }), ...this.rawError() }))
      .pipe(catchError((error: unknown) => this.refusedBatch(error)));
  }

  /** K65 M1 — cập nhật trạng thái + ghi chú của một phòng (POST /Update, quyền Update). Thân luôn đủ trường (`buildUpdatePayload`). */
  update(body: HousekeepingUpdateCommand): Observable<ApiResponseData<HousekeepingUpdateResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<HousekeepingUpdateResultDTO>>(this.url + '/Update', body));
  }

  /** K65 M2 — đổi nhanh, giữ ghi chú (POST /QuickUpdate, quyền Update). */
  quickUpdate(body: HousekeepingQuickUpdateCommand): Observable<ApiResponseData<HousekeepingUpdateResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<HousekeepingUpdateResultDTO>>(this.url + '/QuickUpdate', body));
  }

  /** K65 M3 — đặt trạng thái cho nhiều phòng (POST /BatchUpdate, quyền Update). MỘT RequestId cho mỗi NỘI DUNG gửi (bấm lại đúng nội dung giữ mã; nội dung khác mã khác — máy chủ chỉ so đích + tập phòng của mã đã dùng (khác ⇒ REQUEST_ID_CONFLICT), không so ngày / giá trị mong đợi, R-05-03-20). */
  batchUpdate(body: HousekeepingBatchCommand): Observable<ApiResponseData<HousekeepingBatchResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<HousekeepingBatchResultDTO>>(this.url + '/BatchUpdate', body, this.rawError()))
      .pipe(catchError((error: unknown) => this.refusedBatch(error)));
  }

  /** M3 — Thử lại dòng lỗi (POST /BatchRetry, quyền Update). RequestId MỚI cho mỗi ý định thử lại (bấm lại đúng nội dung sau khi mất phản hồi giữ mã). */
  batchRetry(body: HousekeepingBatchRetryCommand): Observable<ApiResponseData<HousekeepingBatchResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<HousekeepingBatchResultDTO>>(this.url + '/BatchRetry', body, this.rawError()))
      .pipe(catchError((error: unknown) => this.refusedBatch(error)));
  }

  /** M4 — Tiếp tục lô Dừng do ERR-DAY (POST /BatchResume, quyền Update). */
  batchResume(body: HousekeepingBatchResumeCommand): Observable<ApiResponseData<HousekeepingBatchResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<HousekeepingBatchResultDTO>>(this.url + '/BatchResume', body, this.rawError()))
      .pipe(catchError((error: unknown) => this.refusedBatch(error)));
  }

  /** Xin lỗi HTTP NGUYÊN VẸN (đọc được status); lõi khi đó không toast chung và không đổi lỗi thành chuỗi. */
  private rawError(): { context: HttpContext } {
    return { context: new HttpContext().set(RAW_ERROR, true) };
  }

  /**
   * Lỗi của lệnh lô: máy chủ TỪ CHỐI rõ (`refusedStatus`) ⇒ phong bì `status: false` mang câu lõi đã đăng ký cho mã 403 theo phạm vi, hoặc câu của máy chủ (400 qua `badRequestText` của lõi; không có câu thì «từ chối (mã …)»);
   * còn lại ném tiếp — không biết máy chủ đã ghi tới đâu. Tham số: lỗi của lời gọi.
   */
  private refusedBatch(error: unknown): Observable<ApiResponseData<HousekeepingBatchResultDTO>> {
    const status = refusedStatus(error);
    if (status === null) return throwError(() => error);
    const http = error as HttpErrorResponse;
    const scoped = inlineForbiddenNotice(status, sessionErrorCode(http), this.inlineForbidden);
    const message = [scoped?.title, scoped?.description].filter(Boolean).join(' ')
      || (status === 400 ? badRequestText(http, httpErrorTranslator(this.translate))?.text : http.error?.message)
      || this.translate.instant('housekeeping.batch.refused', { status });
    return of({ status: false, message, data: null } as unknown as ApiResponseData<HousekeepingBatchResultDTO>);
  }
}
