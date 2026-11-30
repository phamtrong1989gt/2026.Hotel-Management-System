// reservation.service.ts — gọi các endpoint của api/main/Reservation (api.yaml, đợt 1). Lệnh ghi qua mutation pipe (KHÔNG retry — mất phản hồi xử lý bằng RequestId).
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
  ReservationRoomDTO, ReservationRoomGuestsDTO, ReservationRoomPriceDTO, ReservationRoomSaveResultDTO, ReservationVipGuestDTO,
} from './reservation.model';
import {
  AddGuestPayload, AddNewGuestPayload, CreateReservationPayload, ExportRoomsPayload, RemoveGuestPayload, ReservationAvailabilityDTO, ReservationFormContextDTO, ReservationGuestSaveResultDTO,
  ReservationPriceQuoteDTO, ReservationSaveResultDTO, ToggleNoIdPayload, UpdateGuestTimePayload,
} from './reservation.command.model';

@Injectable()
export class ReservationService extends BaseCrudService<ReservationDTO, never> {
  constructor(http: HttpClient, appClientSettings: AppClientSettings, appCommon: AppCommonService) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/Reservation');
  }

  /** Hộp đơn: đơn mới nhất theo Id (không nạp phòng-đơn). */
  detail(id: number): Observable<ApiResponseData<ReservationDetailDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ReservationDetailDTO>>(`${this.url}/GetById/${id}`));
  }

  /** Dải đơn tạm giữ quá hạn. */
  holdAlert(): Observable<ApiResponseData<ReservationHoldAlertDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ReservationHoldAlertDTO>>(this.url + '/GetOverdueHoldCount'));
  }

  /** Bảng Danh sách phòng của một đơn. */
  rooms(params: Record<string, unknown>): Observable<ApiResponseData<ReservationRoomDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ReservationRoomDTO[]>>(this.url + '/SearchRooms', this.appCommon.getHeaders(params)));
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

  /** Xuất danh sách phòng-đơn của một đơn: thành công trả tệp (blob), từ chối trả JSON (đọc lý do từ blob). */
  exportRooms(payload: ExportRoomsPayload): Observable<HttpResponse<Blob>> {
    return this.exportRequest(payload as any, '/ExportRooms');
  }
}
