// room-plan.service.ts — extends BaseCrudService. baseUrl = serverAPI + feDomain.apiPrefix (/api/main) + '/RoomPlan' (api.yaml baseRoute api/main/RoomPlan, endpointMode raw).
// Module KHÔNG sở hữu bảng (A-119): KHÔNG create / edit / delete / export / import — màn gọi 8 trong 10 endpoint của api.yaml (GetCreateContext / SearchPartners không còn gọi từ 2026-12-08: hộp tạo đơn tra cứu qua ReservationService). Đọc (Index · CreateReservation) ⇒ pipe mặc định;
// ghi DUY NHẤT CreateReservation (K02) ⇒ mutation pipe (KHÔNG thử lại tự động — chống gửi lặp bằng RequestId, R-05-04-26).
// THEO KHÁCH SẠN (A-83): KHÔNG tham số HotelId — máy chủ suy khách sạn từ vai trò đang dùng. Mảng của truy vấn đi thành khoá lặp (`roomTypeIds=1&roomTypeIds=2`).

import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import {
  CreateReservationByRoomCommand, RoomPlanCalendarDTO, RoomPlanCalendarQuery, RoomPlanContextDTO, RoomPlanFilterQuery,
  RoomPlanRoomCheckDTO, RoomPlanRoomCheckQuery, RoomPlanRoomDTO, RoomPlanRoomDetailDTO, RoomPlanRoomHitDTO, RoomPlanRoomsQuery, RoomPlanSaveResultDTO, RoomPlanSearchRoomQuery,
  RoomPlanSummaryDTO,
} from './room-plan.model';
import { toHttpParams } from './room-plan.util';

@Injectable()
export class RoomPlanService extends BaseCrudService<RoomPlanRoomDTO, never> {
  constructor(
    http: HttpClient,
    appClientSettings: AppClientSettings,
    appCommon: AppCommonService,
  ) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/RoomPlan');
  }

  /** Ngày hệ thống, cận ngày đầu, khoảng xem, cỡ trang, chu kỳ tự nạp + danh mục lọc (GET /GetContext, quyền Index). */
  getContext(): Observable<ApiResponseData<RoomPlanContextDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<RoomPlanContextDTO>>(this.url + '/GetContext'));
  }

  /** Mười hai ô đếm + nhóm khu ▸ tầng + số phòng ngoài tập cho thuê (GET /GetSummary, quyền Index). Tham số: bộ lọc khu / tầng / loại / mã đặt phòng. */
  getSummary(filter: RoomPlanFilterQuery): Observable<ApiResponseData<RoomPlanSummaryDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<RoomPlanSummaryDTO>>(this.url + '/GetSummary', this.appCommon.getHeaders(toHttpParams(filter))));
  }

  /** Một trang phòng (≤ 50) của MỘT nhóm tầng / nhóm ngoài tập (GET /GetRooms, quyền Index; phân trang máy chủ). Lịch gửi FromDate + Days để nhận thanh đơn. */
  getRooms(query: RoomPlanRoomsQuery): Observable<ApiResponseData<RoomPlanRoomDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<RoomPlanRoomDTO[]>>(this.url + '/GetRooms', this.appCommon.getHeaders(toHttpParams(query))));
  }

  /** Hàng công suất + khối Chưa gán phòng của khoảng xem (GET /GetCalendar, quyền Index). */
  getCalendar(query: RoomPlanCalendarQuery): Observable<ApiResponseData<RoomPlanCalendarDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<RoomPlanCalendarDTO>>(this.url + '/GetCalendar', this.appCommon.getHeaders(toHttpParams(query))));
  }

  /** Ô Tìm phòng: mã phòng chứa chuỗi trong cả khách sạn, kèm khu / tầng / số trang (GET /SearchRooms, quyền Index). */
  searchRooms(query: RoomPlanSearchRoomQuery): Observable<ApiResponseData<RoomPlanRoomHitDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<RoomPlanRoomHitDTO[]>>(this.url + '/SearchRooms', this.appCommon.getHeaders(toHttpParams(query))));
  }

  /** Bảng chi tiết MỘT phòng tại ngày hệ thống (GET /GetRoomDetail/{id}, quyền Index; khách sạn khác ⇒ 403). */
  getRoomDetail(id: number): Observable<ApiResponseData<RoomPlanRoomDetailDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<RoomPlanRoomDetailDTO>>(this.url + '/GetRoomDetail/' + encodeURIComponent(String(id))));
  }

  /** Kiểm từng phòng TRƯỚC khi mở hộp và mỗi lần đổi giờ / loại thuê (GET /CheckRooms, quyền CreateReservation; chỉ đọc, KHÔNG giữ chỗ). */
  checkRooms(query: RoomPlanRoomCheckQuery): Observable<ApiResponseData<RoomPlanRoomCheckDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<RoomPlanRoomCheckDTO[]>>(this.url + '/CheckRooms', this.appCommon.getHeaders(toHttpParams(query))));
  }

  /** K02 — tạo MỘT đơn, mỗi phòng một phòng-đơn Booked (POST /CreateReservation, quyền CreateReservation). Thân dựng bằng `buildCreateCommand` + RequestId theo ý định. */
  createReservation(body: CreateReservationByRoomCommand): Observable<ApiResponseData<RoomPlanSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<RoomPlanSaveResultDTO>>(this.url + '/CreateReservation', body));
  }
}
