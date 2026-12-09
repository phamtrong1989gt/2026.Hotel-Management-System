// folio.service.ts — gọi 28 endpoint của `api/main/Folio` (api.yaml: 16 đợt 1 + 7 đợt 2 + 4 đợt 3 + AmountPreview dev 2026-12-03). Lệnh ghi qua mutation pipe (KHÔNG retry — mất phản hồi xử lý bằng RequestId); KHÔNG create / edit / delete / export của khung.
// `FolioPickerService` đọc danh sách đơn của Đặt phòng (`api/main/Reservation/SearchPaged`) cho màn chọn đơn của route `folio` — Folio chưa có endpoint tìm đơn riêng (ghi GAP).
import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import {
  AdjustPartialPayload, CancelTransactionPayload, ClearPageInfoPayload, FolioBillDTO, FolioBillParams, FolioCheckoutConditionDTO, FolioClearResultDTO, FolioContextKind, FolioOverviewDTO,
  FolioOrderSummaryDTO, FolioOverviewParams, FolioPageInfoDTO, FolioPageInfoSaveResultDTO, FolioPostContextDTO, FolioPostResultDTO, FolioPrintResultDTO, FolioReceiptDTO, FolioReceiptParams, FolioReservationRow,
  FolioSettingDTO, FolioSettingSaveResultDTO, FolioTransactionDetailDTO, FolioTransactionPageDTO, FolioTransactionParams, MoveTransactionPayload, PostCompensationPayload, PostDiscountPayload,
  PostPaymentAllBillsPayload, PostPaymentOnBehalfPayload, FolioAmountPreviewDTO, FolioShortcutCountDTO, AdjustAfterPayload, FolioAdjustResultDTO, FolioBatchResultDTO, FolioRoomChargeParams, FolioRoomChargePreviewDTO, PostRoomChargePayload, PostServiceByRoomPayload, PostPaymentPayload, PostServicePayload, ReceiptPrintPayload, ReplaceTransactionPayload, SavePageInfoPayload, SaveSettingPayload,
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

  /** Bill của đơn (mỗi bill CÓ giao dịch một dòng), lọc theo dấu số dư / Folio chưa đóng sổ (M12; phân trang chuẩn — `totalRecord` = tổng bill thoả lọc). */
  bills(params: FolioBillParams): Observable<ApiResponseData<FolioBillDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<FolioBillDTO[]>>(this.url + '/SearchBills', this.appCommon.getHeaders(params)));
  }

  /** M20: danh sách Folio chọn được + thân phiếu thanh toán (Folio / trang trống ⇒ chỉ danh sách). */
  receipt(params: FolioReceiptParams): Observable<ApiResponseData<FolioReceiptDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<FolioReceiptDTO>>(this.url + '/ReceiptView', this.appCommon.getHeaders(params)));
  }

  /** M24: điều kiện trả phòng (GATE-03 / GATE-04 xem trước) của một Folio phòng-đơn. */
  checkoutCondition(reservationId: number, folioKey: number): Observable<ApiResponseData<FolioCheckoutConditionDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<FolioCheckoutConditionDTO>>(this.url + '/CheckoutCondition', this.appCommon.getHeaders({ reservationId, folioKey })));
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

  /** M15 / M16: chuyển trang hoặc chuyển Folio (K17; một quyền `MoveTransaction`). */
  moveTransaction(payload: MoveTransactionPayload): Observable<ApiResponseData<FolioPostResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<FolioPostResultDTO>>(this.url + '/MoveTransaction', payload));
  }

  /** M20: ghi nhận MỘT lần in phiếu (chỉ nhật ký); FE gọi RỒI mới mở hộp in của trình duyệt. */
  receiptPrint(payload: ReceiptPrintPayload): Observable<ApiResponseData<FolioPrintResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<FolioPrintResultDTO>>(this.url + '/ReceiptPrint', payload));
  }

  /** M11: thanh toán thay khách bỏ đi (K15, có lý do). */
  postPaymentOnBehalf(payload: PostPaymentOnBehalfPayload): Observable<ApiResponseData<FolioPostResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<FolioPostResultDTO>>(this.url + '/PostPaymentOnBehalf', payload));
  }

  /** M12: thanh toán các bill còn số dư (một lệnh nguyên tử). */
  postPaymentAllBills(payload: PostPaymentAllBillsPayload): Observable<ApiResponseData<FolioPostResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<FolioPostResultDTO>>(this.url + '/PostPaymentAllBills', payload));
  }

  /** M14: huỷ và ghi lại một giao dịch cùng ngày (K18). */
  replaceTransaction(payload: ReplaceTransactionPayload): Observable<ApiResponseData<FolioPostResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<FolioPostResultDTO>>(this.url + '/ReplaceTransaction', payload));
  }

  /** M25: lưu cấu hình Folio (quyền Edit). */
  saveSetting(payload: SaveSettingPayload): Observable<ApiResponseData<FolioSettingSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<FolioSettingSaveResultDTO>>(this.url + '/SaveSetting', payload));
  }

  // ── Đợt 3 (A-136) ──
  /** M17: xem trước tiền phòng của một biến thể (quyền PostRoomCharge; chỉ đọc). */
  roomChargePreview(params: FolioRoomChargeParams): Observable<ApiResponseData<FolioRoomChargePreviewDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<FolioRoomChargePreviewDTO>>(this.url + '/RoomChargePreview', this.appCommon.getHeaders(params)));
  }

  /** Khối tóm tắt tiền (dev 2026-12-03): xem trước tiền MỘT dòng — máy chủ tính bằng CHUNG FolioMath.Compute; tham số phẳng hoá bằng `amountQueryParams`. */
  amountPreview(params: Record<string, string | number | boolean>): Observable<ApiResponseData<FolioAmountPreviewDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<FolioAmountPreviewDTO>>(this.url + '/AmountPreview', this.appCommon.getHeaders(params)));
  }

  /** M18 / M19: Commit tiền phòng theo lô (K14); Thử lại / Tiếp tục = retryOfRequestId + mã MỚI. */
  postRoomCharge(payload: PostRoomChargePayload): Observable<ApiResponseData<FolioBatchResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<FolioBatchResultDTO>>(this.url + '/PostRoomCharge', payload));
  }

  /** M7: ghi dịch vụ theo số phòng — xem trước (preview true) hoặc ghi theo lô (K13). */
  postServiceByRoom(payload: PostServiceByRoomPayload): Observable<ApiResponseData<FolioBatchResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<FolioBatchResultDTO>>(this.url + '/PostServiceByRoom', payload));
  }

  /** M21 – M23: điều chỉnh sau Check-out — xem trước (điều kiện mở, dòng đã tính, bill) hoặc ghi (K19). */
  adjustAfter(payload: AdjustAfterPayload): Observable<ApiResponseData<FolioAdjustResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<FolioAdjustResultDTO>>(this.url + '/Adjust', payload));
  }
}

/** Danh sách đơn cho màn chọn đơn: cùng `api/main/Reservation/SearchPaged` của Đặt phòng (cần quyền Reservation/Index). */
@Injectable()
export class FolioPickerService extends BaseCrudService<FolioReservationRow, never> {
  private readonly folioUrl: string;

  /** Gốc là api Đặt phòng (đọc danh sách đơn); giữ thêm gốc api Folio cho phần bổ sung số dư / mã phòng. */
  constructor(http: HttpClient, appClientSettings: AppClientSettings, appCommon: AppCommonService) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/Reservation');
    this.folioUrl = appClientSettings.settings.serverAPI + '/api/main/Folio';
  }

  /** Mã phòng + Folio còn nợ của các đơn đang hiện (GET GetOrderSummaries của Folio, quyền Folio/Index). */
  orderSummaries(reservationIds: number[]): Observable<ApiResponseData<FolioOrderSummaryDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<FolioOrderSummaryDTO[]>>(this.folioUrl + '/GetOrderSummaries', this.appCommon.getHeaders({ reservationIds })));
  }

  /** Số đơn theo lối tắt cho hàng chip (GET Count của Đặt phòng: cùng tham số lọc của SearchPaged, máy chủ bỏ `shortcut` / trang / sắp). */
  count(params: Record<string, unknown>): Observable<ApiResponseData<FolioShortcutCountDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<FolioShortcutCountDTO[]>>(this.url + '/Count', this.appCommon.getHeaders(params)));
  }
}
