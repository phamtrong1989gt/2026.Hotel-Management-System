// reservation.service.ts — gọi các endpoint của api/main/Reservation (api.yaml, đợt 1 + đợt 2 A-113). Lệnh ghi qua mutation pipe (KHÔNG retry — mất phản hồi xử lý bằng RequestId).
import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { HttpResponse } from '@angular/common/http';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import {
  AssignRoomPayload, CheckInPayload, ReservationCheckInPrecheckDTO, ReservationDTO, ReservationDetailDTO, ReservationEmptyRoomsDTO, ReservationHoldAlertDTO, ReservationRoomCountsDTO,
  ReservationRoomDTO, ReservationRoomGuestsDTO, ReservationRoomPriceDTO, ReservationRoomSaveResultDTO, ReservationStatusCountDTO, ReservationVipGuestDTO,
} from './reservation.model';
import {
  AddGuestPayload, AddNewGuestPayload, CreateReservationPayload, ExportRoomsPayload, RemoveGuestPayload, ReservationAvailabilityDTO, ReservationFormContextDTO, ReservationGuestSaveResultDTO,
  ReservationPriceQuoteDTO, ReservationSaveResultDTO, ToggleNoIdPayload, UpdateGuestTimePayload, ReservationChangePreviewDTO, ReservationGuestCustomerOption,
} from './reservation.command.model';
import {
  AddReservationRoomPayload, CancelRoomPayload, ChangePartnerPayload, ChangeRoomPayload, ChangeRoomTypePayload, ChargeCancelFeePayload, CheckOutPayload, ConfirmHoldPayload,
  EditReservationRoomPayload, ReservationCancelPrecheckDTO, ReservationCheckOutPrecheckDTO, ReservationFeeResultDTO, ReservationRoomMoveDTO, UpdateReservationPayload,
} from './reservation.edit.model';
import { ReservationUndoPrecheckDTO, UndoRoomPayload } from './reservation.undo.model';
import type { CreateCustomerOption } from './reservation.create.util';
import {
  BatchLogRowDTO, BatchPreviewDTO, BatchPreviewPayload, BatchResultDTO, BatchResumePayload, BatchRetryPayload, BatchRunPayload, ImportApplyPayload, ImportPreviewDTO, ImportPreviewPayload, SuggestionDTO,
} from './reservation.batch.model';
import { partnerSearchParams, type ReservationPartnerGroupOption, type ReservationPartnerOption } from './reservation.ui.util';
import {
  EditRoomPricesPayload, ReservationHistoryPageDTO, ReservationMoneySummaryDTO, ReservationTodayWorkDTO, ReservationTransactionListDTO, ReservationPriceGridDTO, ReservationRoomPricesResultDTO,
} from './reservation.detail.model';

@Injectable()
export class ReservationService extends BaseCrudService<ReservationDTO, never> {
  constructor(http: HttpClient, appClientSettings: AppClientSettings, appCommon: AppCommonService) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/Reservation');
  }

  /** Hộp đơn: đơn mới nhất theo Id (không nạp phòng-đơn). */
  detail(id: number): Observable<ApiResponseData<ReservationDetailDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ReservationDetailDTO>>(`${this.url}/GetById/${id}`));
  }

  /** Hàng chip Trạng thái của danh sách (GET Count — dev 2026-12-03, UI-06-01-3): cùng tham số lọc của SearchPaged (máy chủ bỏ trạng thái / trang / sắp), trả `StatusCountRow[]` của lõi. */
  count(params: Record<string, unknown>): Observable<ApiResponseData<ReservationStatusCountDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ReservationStatusCountDTO[]>>(this.url + '/Count', this.appCommon.getHeaders(params)));
  }

  /** Dải đơn tạm giữ quá hạn. */
  holdAlert(): Observable<ApiResponseData<ReservationHoldAlertDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ReservationHoldAlertDTO>>(this.url + '/GetOverdueHoldCount'));
  }

  /** Bảng Danh sách phòng của một đơn. */
  rooms(params: Record<string, unknown>): Observable<ApiResponseData<ReservationRoomDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ReservationRoomDTO[]>>(this.url + '/SearchRooms', this.appCommon.getHeaders(params)));
  }

  /** MỘT phòng-đơn theo Id (HỢP ĐỒNG API A-146: cùng DTO với một dòng của SearchRooms; khác khách sạn ⇒ 403, không có ⇒ NotFound) — hộp con đọc phòng-đơn mới nhất, không quét trang 100 dòng. */
  room(reservationRoomId: number): Observable<ApiResponseData<ReservationRoomDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ReservationRoomDTO>>(`${this.url}/GetRoom/${reservationRoomId}`));
  }

  /** Ô đếm đầu bảng phòng-đơn. */
  roomCounts(params: Record<string, unknown>): Observable<ApiResponseData<ReservationRoomCountsDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ReservationRoomCountsDTO>>(this.url + '/GetRoomCounts', this.appCommon.getHeaders(params)));
  }

  /** Lược đồ giá của một phòng-đơn. */
  roomPrices(reservationRoomId: number): Observable<ApiResponseData<ReservationRoomPriceDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ReservationRoomPriceDTO[]>>(`${this.url}/GetRoomPrices/${reservationRoomId}`));
  }

  /** Khách trong một phòng-đơn. */
  roomGuests(reservationRoomId: number): Observable<ApiResponseData<ReservationRoomGuestsDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ReservationRoomGuestsDTO>>(`${this.url}/GetRoomGuests/${reservationRoomId}`));
  }

  /** Banner khách hạng cao. */
  highlightedGuests(reservationId: number): Observable<ApiResponseData<ReservationVipGuestDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ReservationVipGuestDTO[]>>(`${this.url}/GetHighlightedGuests/${reservationId}`));
  }

  /** Phòng trống của một phòng-đơn Booked. */
  emptyRooms(reservationRoomId: number): Observable<ApiResponseData<ReservationEmptyRoomsDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ReservationEmptyRoomsDTO>>(`${this.url}/GetEmptyRooms/${reservationRoomId}`));
  }

  /** Kiểm trước Check-in (chỉ đọc). */
  checkInPrecheck(reservationRoomId: number): Observable<ApiResponseData<ReservationCheckInPrecheckDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ReservationCheckInPrecheckDTO>>(`${this.url}/GetCheckInPrecheck/${reservationRoomId}`));
  }

  /** K04 gán / sửa phòng. */
  assignRoom(payload: AssignRoomPayload): Observable<ApiResponseData<ReservationRoomSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ReservationRoomSaveResultDTO>>(this.url + '/AssignRoom', payload));
  }

  /** K05 Check-in. */
  checkIn(payload: CheckInPayload): Observable<ApiResponseData<ReservationRoomSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ReservationRoomSaveResultDTO>>(this.url + '/CheckIn', payload));
  }
  /** Ngữ cảnh form tạo đơn (ngày hệ thống, giờ chuẩn, CF-10 / CF-16, thanh toán, nguồn đặt phòng). */
  formContext(): Observable<ApiResponseData<ReservationFormContextDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ReservationFormContextDTO>>(this.url + '/GetFormContext'));
  }

  /** Tồn theo loại phòng cho [ngày nhận, ngày trả) (chỉ tham khảo; lúc lưu máy chủ tính lại dưới khoá). */
  availability(params: Record<string, unknown>): Observable<ApiResponseData<ReservationAvailabilityDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ReservationAvailabilityDTO[]>>(this.url + '/GetAvailability', this.appCommon.getHeaders(params)));
  }

  /** Giá tham khảo từng đêm của một (loại phòng, nhóm nguồn khách). */
  priceQuote(params: Record<string, unknown>): Observable<ApiResponseData<ReservationPriceQuoteDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ReservationPriceQuoteDTO>>(this.url + '/GetPriceQuote', this.appCommon.getHeaders(params)));
  }

  /** K01 tạo đơn theo loại phòng. */
  createReservation(payload: CreateReservationPayload): Observable<ApiResponseData<ReservationSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ReservationSaveResultDTO>>(this.url + '/CreateReservation', payload));
  }

  /** Gán khách có sẵn vào phòng-đơn. */
  addGuest(payload: AddGuestPayload): Observable<ApiResponseData<ReservationGuestSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ReservationGuestSaveResultDTO>>(this.url + '/AddGuest', payload));
  }

  /** Thêm khách mới (CMD-04) rồi gán. */
  addNewGuest(payload: AddNewGuestPayload): Observable<ApiResponseData<ReservationGuestSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ReservationGuestSaveResultDTO>>(this.url + '/AddNewGuest', payload));
  }

  /** Sửa giờ vào / rời của một dòng khách. */
  updateGuestTime(payload: UpdateGuestTimePayload): Observable<ApiResponseData<ReservationGuestSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ReservationGuestSaveResultDTO>>(this.url + '/UpdateGuestTime', payload));
  }

  /** Gỡ khách khỏi phòng (ghi giờ rời). */
  removeGuest(payload: RemoveGuestPayload): Observable<ApiResponseData<ReservationGuestSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ReservationGuestSaveResultDTO>>(this.url + '/RemoveGuest', payload));
  }

  /** Bật / tắt Không có giấy tờ của một dòng khách. */
  toggleNoId(payload: ToggleNoIdPayload): Observable<ApiResponseData<ReservationGuestSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ReservationGuestSaveResultDTO>>(this.url + '/ToggleNoIdDocument', payload));
  }

  // ───────────── ĐỢT 2 (A-113): sửa đơn, phòng-đơn, nhạy cảm, đổi phòng, Check-out, Huỷ / NoShow, phí huỷ ─────────────

  /** Sửa thông tin đơn (quyền Edit). */
  editReservation(payload: UpdateReservationPayload): Observable<ApiResponseData<ReservationSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ReservationSaveResultDTO>>(this.url + '/Edit', payload));
  }

  /** Xác nhận đặt phòng của đơn tạm giữ (quyền Edit). */
  confirmHold(payload: ConfirmHoldPayload): Observable<ApiResponseData<ReservationSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ReservationSaveResultDTO>>(this.url + '/ConfirmHold', payload));
  }

  /** K03 thêm một phòng-đơn vào đơn. */
  addRoom(payload: AddReservationRoomPayload): Observable<ApiResponseData<ReservationRoomSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ReservationRoomSaveResultDTO>>(this.url + '/AddRoom', payload));
  }

  /** Cập nhật ngày / số khách / ghi chú của phòng-đơn (rút ngắn Checkin: máy chủ kiểm ShortenStay). */
  editRoom(payload: EditReservationRoomPayload): Observable<ApiResponseData<ReservationRoomSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ReservationRoomSaveResultDTO>>(this.url + '/EditRoom', payload));
  }

  /** Đổi đối tác của đơn. */
  changePartner(payload: ChangePartnerPayload): Observable<ApiResponseData<ReservationSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ReservationSaveResultDTO>>(this.url + '/ChangePartner', payload));
  }

  /** Đổi loại phòng của phòng-đơn Booked. */
  changeRoomType(payload: ChangeRoomTypePayload): Observable<ApiResponseData<ReservationRoomSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ReservationRoomSaveResultDTO>>(this.url + '/ChangeRoomType', payload));
  }

  /** Phòng đổi được của phòng-đơn Checkin (chỉ đọc). */
  moveRooms(reservationRoomId: number): Observable<ApiResponseData<ReservationEmptyRoomsDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ReservationEmptyRoomsDTO>>(`${this.url}/GetMoveRooms/${reservationRoomId}`));
  }

  /** Lịch sử đổi phòng của một phòng-đơn (khối IV). */
  roomMoves(reservationRoomId: number): Observable<ApiResponseData<ReservationRoomMoveDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ReservationRoomMoveDTO[]>>(`${this.url}/GetRoomMoves/${reservationRoomId}`));
  }

  /** K06 đổi phòng. */
  changeRoom(payload: ChangeRoomPayload): Observable<ApiResponseData<ReservationRoomSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ReservationRoomSaveResultDTO>>(this.url + '/ChangeRoom', payload));
  }

  /** Dữ liệu hộp Check-out (bill còn số dư, giờ rời mặc định, rời sớm, vướng GATE-03 — chỉ đọc). */
  checkOutPrecheck(reservationRoomId: number): Observable<ApiResponseData<ReservationCheckOutPrecheckDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ReservationCheckOutPrecheckDTO>>(`${this.url}/GetCheckOutPrecheck/${reservationRoomId}`));
  }

  /** K07 Check-out. */
  checkOut(payload: CheckOutPayload): Observable<ApiResponseData<ReservationRoomSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ReservationRoomSaveResultDTO>>(this.url + '/CheckOut', payload));
  }

  /** Dữ liệu hộp Huỷ / NoShow (bill, phí gợi ý, lý do bắt buộc, vướng GATE-04 — chỉ đọc). */
  cancelPrecheck(reservationRoomId: number): Observable<ApiResponseData<ReservationCancelPrecheckDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ReservationCancelPrecheckDTO>>(`${this.url}/GetCancelPrecheck/${reservationRoomId}`));
  }

  /** K08 Huỷ một phòng-đơn. */
  cancelRoom(payload: CancelRoomPayload): Observable<ApiResponseData<ReservationRoomSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ReservationRoomSaveResultDTO>>(this.url + '/Cancel', payload));
  }

  /** K09 Khách không đến một phòng-đơn. */
  noShowRoom(payload: CancelRoomPayload): Observable<ApiResponseData<ReservationRoomSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ReservationRoomSaveResultDTO>>(this.url + '/NoShow', payload));
  }

  /** Ghi phí huỷ qua Folio (RequestId RIÊNG, gọi TRƯỚC lệnh Huỷ). */
  chargeCancelFee(payload: ChargeCancelFeePayload): Observable<ApiResponseData<ReservationFeeResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ReservationFeeResultDTO>>(this.url + '/ChargeCancelFee', payload));
  }

  // ───────────── ĐỢT 3 (A-127): hoàn tác MỘT phòng-đơn (K10 / K11 / K12) ─────────────
  /** Dữ liệu hộp hoàn tác (loại, cùng ngày hệ thống, vướng xem trước, cảnh báo — chỉ đọc). */
  undoPrecheck(reservationRoomId: number): Observable<ApiResponseData<ReservationUndoPrecheckDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ReservationUndoPrecheckDTO>>(`${this.url}/GetUndoPrecheck/${reservationRoomId}`));
  }

  /** Hoàn tác theo loại: UndoCheckIn · UndoCheckOut · UndoCancel (mỗi action MỘT quyền riêng). */
  undo(kind: 'UndoCheckIn' | 'UndoCheckOut' | 'UndoCancel', payload: UndoRoomPayload): Observable<ApiResponseData<ReservationRoomSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ReservationRoomSaveResultDTO>>(`${this.url}/${kind}`, payload));
  }

  // ───────────── ĐỢT 4 (A-137): khung lô F-06-11 / 12 / 13 ─────────────
  /** Xem trước lô (không ghi, không giữ chỗ). */
  batchPreview(payload: BatchPreviewPayload): Observable<ApiResponseData<BatchPreviewDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<BatchPreviewDTO>>(this.url + '/BatchPreview', payload));
  }

  /** Xác nhận và chạy lô (RequestId của ý định — gửi lại ⇒ bảng kết quả cũ, chỉ chạy dòng chưa có kết quả). */
  batchRun(payload: BatchRunPayload): Observable<ApiResponseData<BatchResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<BatchResultDTO>>(this.url + '/BatchRun', payload));
  }

  /** Thử lại các dòng Lỗi (RequestId MỚI). */
  batchRetry(payload: BatchRetryPayload): Observable<ApiResponseData<BatchResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<BatchResultDTO>>(this.url + '/BatchRetry', payload));
  }

  /** Tiếp tục lô Dừng do ERR-DAY sau khi xác nhận ngày mới. */
  batchResume(payload: BatchResumePayload): Observable<ApiResponseData<BatchResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<BatchResultDTO>>(this.url + '/BatchResume', payload));
  }

  /** Tab nhật ký lô của MỘT đơn (Status nhiều giá trị gửi «2,3» — binder dấu phẩy của BE). */
  batchLog(reservationId: number, status: number[], pageIndex: number, pageSize: number): Observable<ApiResponseData<BatchLogRowDTO[]>> {
    const query: Record<string, unknown> = { reservationId, pageIndex, pageSize };
    if (status.length > 0) query['status'] = status.join(',');
    return this.applyDefaultPipe(this.http.get<ApiResponseData<BatchLogRowDTO[]>>(this.url + '/BatchLog', this.appCommon.getHeaders(query)));
  }

  /** Bảng kết quả từng dòng của MỘT lô (lô nhập: gộp lô con). */
  batch(batchId: number): Observable<ApiResponseData<BatchResultDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<BatchResultDTO>>(`${this.url}/GetBatch/${batchId}`));
  }

  /** VW-19 gợi ý xếp phòng (chỉ đọc, không giữ chỗ). */
  suggestRooms(reservationId: number): Observable<ApiResponseData<SuggestionDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<SuggestionDTO>>(`${this.url}/SuggestRooms/${reservationId}`));
  }

  /** Tải tệp mẫu CSV nhập danh sách khách. */
  importGuestsTemplate(): Observable<HttpResponse<Blob>> {
    return this.http.get(this.url + '/ImportGuestsTemplate', { responseType: 'blob', observe: 'response' });
  }

  /** Tải tệp nhập khách (CSV UTF-8 / xlsx) lên chỗ tạm ⇒ trang xem trước đầu. */
  importGuestsUpload(reservationId: number, file: File): Observable<ApiResponseData<ImportPreviewDTO>> {
    const form = new FormData();
    form.append('file', file, file.name);
    return this.applyMutationPipe(this.http.post<ApiResponseData<ImportPreviewDTO>>(`${this.url}/ImportGuestsUpload/${reservationId}`, form));
  }

  /** Xem trước tệp nhập đã tải (trang 100 dòng, lọc mức). */
  importGuestsPreview(payload: ImportPreviewPayload): Observable<ApiResponseData<ImportPreviewDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ImportPreviewDTO>>(this.url + '/ImportGuestsPreview', payload));
  }

  /** Áp dụng nhập khách bằng lô (chính sách trùng bắt buộc). */
  importGuestsApply(payload: ImportApplyPayload): Observable<ApiResponseData<BatchResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<BatchResultDTO>>(this.url + '/ImportGuestsApply', payload));
  }

  /**
   * URL TUYỆT ĐỐI (`serverAPI` + đường dẫn) cho ô TÌM của lõi `ct-select-for-api` / `ct-field type="select-api"` (#110 A1 — B-1 / B-1b): ô lõi gọi THẲNG `dataSource`, KHÔNG tự nối
   * `serverAPI` (doc-v3 `ct-select/ct-field-select-api`) ⇒ đường tương đối `api/main/…` đi tới máy chủ FE, nhận `index.html`, lỗi bị nuốt ⇒ luôn «Không có kết quả». Khuôn `customer.service.ts`.
   */
  get partnerSearchUrl(): string { return `${this.url}/SearchPartners`; }
  /** URL TUYỆT ĐỐI ô tìm nhóm đối tác (xem {@link partnerSearchUrl}). */
  get partnerGroupSearchUrl(): string { return `${this.url}/SearchPartnerGroups`; }
  /** URL TUYỆT ĐỐI ô tìm «Khách cũ» (SearchGuestCustomers — máy chủ CHỈ nhận POST nên ô dùng phải đặt `searchMethod="post"`, A-243; quyền ManageGuest, R-06-09-5; xem {@link partnerSearchUrl}). */
  get guestSearchUrl(): string { return `${this.url}/SearchGuestCustomers`; }

  /** Gợi ý «Khách có hồ sơ (n)» của hộp Khách mới (#110 A4 — G-10): cùng dữ liệu ô Khách cũ (≤ 20, nhãn «Họ tên · số giấy tờ · SĐT»). Từ khoá thường là SỐ GIẤY TỜ đang gõ ⇒ gửi trong thân POST, không lên URL (decisions #133). */
  searchGuestCustomers(key: string): Observable<ApiResponseData<ReservationGuestCustomerOption[]>> {
    return this.applyDefaultPipe(this.http.post<ApiResponseData<ReservationGuestCustomerOption[]>>(this.guestSearchUrl, { key }));
  }

  /** Nhóm nguồn khách của khách sạn đang làm việc (HỢP ĐỒNG API A-146: ≤ 20, `[{ id, code, name, status }]`); `activeOnly` = chỉ nhóm đang Sử dụng (ô chọn MỚI — chốt 7). */
  partnerGroups(key: string, activeOnly: boolean): Observable<ApiResponseData<ReservationPartnerGroupOption[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ReservationPartnerGroupOption[]>>(this.url + '/SearchPartnerGroups', this.appCommon.getHeaders({ key, activeOnly })));
  }

  /** Đối tác của khách sạn đang làm việc (≤ 20, sắp theo tên); `activeOnly` = chỉ đối tác đang Sử dụng — lượt key rỗng làm danh sách BAN ĐẦU của ô chọn (mở ô thấy ngay). */
  partners(key: string, activeOnly: boolean, partnerGroupId?: number | null): Observable<ApiResponseData<ReservationPartnerOption[]>> {
    // partnerGroupId (BE mới 2026-12-03 — nhóm đối tác chọn trước): chỉ đối tác THUỘC nhóm; vắng ⇒ mọi nhóm (hộp Đổi đối tác, như cũ).
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ReservationPartnerOption[]>>(this.url + '/SearchPartners', this.appCommon.getHeaders(partnerSearchParams(key, activeOnly, partnerGroupId))));
  }

  /** Khách có hồ sơ theo từ khoá (họ tên / điện thoại; ≤ 20, `[{ id, fullName, phone, email }]` — VW-09, A-109) — gợi ý dưới ô người đặt của form tạo đơn. POST: từ khoá có thể là số giấy tờ, không để trên địa chỉ (A-243). */
  searchCustomers(key: string): Observable<ApiResponseData<CreateCustomerOption[]>> {
    return this.applyDefaultPipe(this.http.post<ApiResponseData<CreateCustomerOption[]>>(this.url + '/SearchCustomers', { key }));
  }

  /** Xuất danh sách phòng-đơn của một đơn: thành công trả tệp (blob), từ chối trả JSON (đọc lý do từ blob). */
  exportRooms(payload: ExportRoomsPayload): Observable<HttpResponse<Blob>> {
    return this.exportRequest(payload as any, '/ExportRooms');
  }

  // ───────────── Hộp CHI TIẾT ĐƠN thiết kế lại (2026-12-03, ui-design-detail.md mục 4 — B1…B5) ─────────────

  /** B1: lưới giá phòng-đơn × đêm của MỘT trang (cùng bộ lọc / phân trang với SearchRooms; cỡ trang 20 / 50 / 100). */
  priceGrid(params: Record<string, unknown>): Observable<ApiResponseData<ReservationPriceGridDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ReservationPriceGridDTO>>(this.url + '/GetPriceGrid', this.appCommon.getHeaders(params)));
  }

  /** B2: xem trước sửa giá theo đêm (không ghi; quyền EditRoomPrice) — POST nên đi mutation pipe (không retry). */
  previewRoomPrices(payload: EditRoomPricesPayload): Observable<ApiResponseData<ReservationRoomPricesResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ReservationRoomPricesResultDTO>>(this.url + '/PreviewRoomPrices', payload));
  }

  /** B2: lưu giá theo đêm — MỘT lệnh, một lý do, RequestId theo ý định (lessons #22). */
  editRoomPrices(payload: EditRoomPricesPayload): Observable<ApiResponseData<ReservationRoomPricesResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ReservationRoomPricesResultDTO>>(this.url + '/EditRoomPrices', payload));
  }

  /** B3: tiền của đơn cho dải đầu (quyền Detail). */
  moneySummary(reservationId: number): Observable<ApiResponseData<ReservationMoneySummaryDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ReservationMoneySummaryDTO>>(`${this.url}/GetMoneySummary/${reservationId}`));
  }

  /** Việc phải xử lý hôm nay của đơn (quyền Detail — R-06-01-30). */
  todayWork(reservationId: number): Observable<ApiResponseData<ReservationTodayWorkDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ReservationTodayWorkDTO>>(`${this.url}/GetTodayWork/${reservationId}`));
  }

  /** B4: toàn bộ giao dịch (dịch vụ + thanh toán) của đơn kèm danh sách Folio (CHỈ XEM). */
  transactions(reservationId: number): Observable<ApiResponseData<ReservationTransactionListDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ReservationTransactionListDTO>>(`${this.url}/GetTransactions/${reservationId}`));
  }

  /** B5: dòng thời gian gộp (nhật ký đơn · giá · đổi phòng · hàng loạt); máy chủ lọc theo quyền, trả `allowedKinds`. */
  history(params: Record<string, unknown>): Observable<ApiResponseData<ReservationHistoryPageDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ReservationHistoryPageDTO>>(this.url + '/GetHistory', this.appCommon.getHeaders(params)));
  }

  // ───────────── Hộp vệ tinh NHÓM B (dev chốt 2026-12-03, ui-review-ve-tinh-B.md mục 6.4) ─────────────

  /** Xem trước đổi nhóm đối tác / đối tác / loại phòng (quyền Detail; không ghi): điều kiện chặn + đêm tính lại / giữ + giá cũ → mới (GAP-3 / GAP-4). */
  previewChange(params: Record<string, unknown>): Observable<ApiResponseData<ReservationChangePreviewDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ReservationChangePreviewDTO>>(this.url + '/PreviewChange', this.appCommon.getHeaders(params)));
  }

  /** Hạng khách cho ô «Hạng khách» của hộp Thêm khách mới (Q8) — danh mục theo khách sạn của module Khách hàng (`Customer/SearchGuestClasses`, quyền Customer/Index); lỗi / thiếu quyền ⇒ hộp ẩn ô. */
  guestClasses(): Observable<ApiResponseData<{ id: number; name: string }[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<{ id: number; name: string }[]>>(this.url.replace(/\/Reservation$/, '/Customer') + '/SearchGuestClasses', this.appCommon.getHeaders({})));
  }
}
