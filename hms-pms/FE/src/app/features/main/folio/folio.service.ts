// folio.service.ts — gọi 16 endpoint của `api/main/Folio` (api.yaml, đợt 1). Lệnh ghi qua mutation pipe (KHÔNG retry — mất phản hồi xử lý bằng RequestId); KHÔNG create / edit / delete / export của khung.
// `FolioPickerService` đọc danh sách đơn của Đặt phòng (`api/main/Reservation/SearchPaged`) cho màn chọn đơn của route `folio` — Folio chưa có endpoint tìm đơn riêng (ghi GAP).
import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import {
  AdjustPartialPayload, CancelTransactionPayload, ClearPageInfoPayload, FolioBillDTO, FolioClearResultDTO, FolioContextKind, FolioOverviewDTO, FolioOverviewParams, FolioPageInfoDTO,
  FolioPageInfoSaveResultDTO, FolioPostContextDTO, FolioPostResultDTO, FolioReservationRow, FolioSettingDTO, FolioSettingSaveResultDTO, FolioTransactionDetailDTO, FolioTransactionPageDTO,
  FolioTransactionParams, PostCompensationPayload, PostDiscountPayload, PostPaymentPayload, PostServicePayload, SavePageInfoPayload, SaveSettingPayload,
} from './folio.model';

@Injectable()
export class FolioService extends BaseCrudService<FolioTransactionDetailDTO, never> {
  constructor(http: HttpClient, appClientSettings: AppClientSettings, appCommon: AppCommonService) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/Folio');
  }

  // ── Đọc ──
  /** M1: tiêu đề đơn, sáu ô tổng hợp, thẻ Folio (10 mỗi trang), thẻ Trang của Folio đang chọn, ngày hệ thống trễ. */
  overview(params: FolioOverviewParams): Observable<ApiResponseData<FolioOverviewDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<FolioOverviewDTO>>(this.url + '/GetFolio', this.appCommon.getHeaders(params)));
  }

  /** M1: giao dịch của MỘT Folio và MỘT trang (kèm dòng nhóm theo loại dịch vụ — KHÔNG phải phân trang chuẩn). */
  transactions(params: FolioTransactionParams): Observable<ApiResponseData<FolioTransactionPageDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<FolioTransactionPageDTO>>(this.url + '/SearchTransactions', this.appCommon.getHeaders(params)));
  }

  /** Bill của đơn (mỗi bill CÓ giao dịch một dòng). */
  bills(reservationId: number): Observable<ApiResponseData<FolioBillDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<FolioBillDTO[]>>(this.url + '/SearchBills', this.appCommon.getHeaders({ reservationId })));
  }

  /** Ngữ cảnh hộp ghi: ngày hệ thống (làm ExpectedDate), CF-08, CF-43, dịch vụ chọn được, phòng-đơn, số dư từng bill, điều kiện mở. */
  postContext(reservationId: number, kind: FolioContextKind, paymentKind?: number | null): Observable<ApiResponseData<FolioPostContextDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<FolioPostContextDTO>>(this.url + '/GetPostContext', this.appCommon.getHeaders({ reservationId, kind, paymentKind: paymentKind ?? null })));
  }

  /** M3: thông tin khách của một bill (chưa có dòng ⇒ hasRow = false). */
  pageInfo(reservationId: number, folioKey: number, page: number): Observable<ApiResponseData<FolioPageInfoDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<FolioPageInfoDTO>>(this.url + '/GetPageInfo', this.appCommon.getHeaders({ reservationId, folioKey, page })));
  }

  /** M25: cấu hình Folio của khách sạn (chưa có dòng ⇒ 6 / 100 / tắt). */
  setting(): Observable<ApiResponseData<FolioSettingDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<FolioSettingDTO>>(this.url + '/GetSetting'));
  }

  /** M2: một giao dịch (chỉ đọc). */
  transaction(id: number): Observable<ApiResponseData<FolioTransactionDetailDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<FolioTransactionDetailDTO>>(`${this.url}/GetTransaction/${id}`));
  }

  // ── Ghi (mọi lệnh ghi tiền mang requestId + expectedDate; lệnh Xoá thông tin khách KHÔNG có requestId — DEV CHỐT 17) ──
  /** M3: lưu thông tin khách của bill (TX-26). */
  savePageInfo(payload: SavePageInfoPayload): Observable<ApiResponseData<FolioPageInfoSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<FolioPageInfoSaveResultDTO>>(this.url + '/SavePageInfo', payload));
  }

  /** M4: xoá thông tin khách của mọi bill của đơn (XF-24). */
  clearPageInfo(payload: ClearPageInfoPayload): Observable<ApiResponseData<FolioClearResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<FolioClearResultDTO>>(this.url + '/ClearPageInfo', payload));
  }

  /** M5: ghi dịch vụ / bán sản phẩm (K13). */
  postService(payload: PostServicePayload): Observable<ApiResponseData<FolioPostResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<FolioPostResultDTO>>(this.url + '/PostService', payload));
  }

  /** M6: điều chỉnh một phần (K13). */
  adjustPartial(payload: AdjustPartialPayload): Observable<ApiResponseData<FolioPostResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<FolioPostResultDTO>>(this.url + '/AdjustPartial', payload));
  }

  /** M8: ghi đền bù. */
  postCompensation(payload: PostCompensationPayload): Observable<ApiResponseData<FolioPostResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<FolioPostResultDTO>>(this.url + '/PostCompensation', payload));
  }

  /** M9: giảm giá toàn đơn. */
  postDiscount(payload: PostDiscountPayload): Observable<ApiResponseData<FolioPostResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<FolioPostResultDTO>>(this.url + '/PostDiscount', payload));
  }

  /** M10: thanh toán · đặt cọc · hoàn tiền · công nợ đối tác (K15). */
  postPayment(payload: PostPaymentPayload): Observable<ApiResponseData<FolioPostResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<FolioPostResultDTO>>(this.url + '/PostPayment', payload));
  }

  /** M13: huỷ giao dịch (ghi giao dịch đảo dấu — K16). */
  cancelTransaction(payload: CancelTransactionPayload): Observable<ApiResponseData<FolioPostResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<FolioPostResultDTO>>(this.url + '/CancelTransaction', payload));
  }

  /** M25: lưu cấu hình Folio (quyền Edit). */
  saveSetting(payload: SaveSettingPayload): Observable<ApiResponseData<FolioSettingSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<FolioSettingSaveResultDTO>>(this.url + '/SaveSetting', payload));
  }
}

/** Danh sách đơn cho màn chọn đơn: cùng `api/main/Reservation/SearchPaged` của Đặt phòng (cần quyền Reservation/Index). */
@Injectable()
export class FolioPickerService extends BaseCrudService<FolioReservationRow, never> {
  constructor(http: HttpClient, appClientSettings: AppClientSettings, appCommon: AppCommonService) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/Reservation');
  }
}
