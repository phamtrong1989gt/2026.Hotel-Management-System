// hotel.service.ts — gen bởi fe-developer (extends BaseCrudService). baseUrl = serverAPI + feDomain.apiPrefix (/api/main) + '/Hotel' (api.yaml baseRoute api/main/Hotel; controller = entity gốc Hotel).
// BaseCrudService CHO SẴN searchPaged · getById · exportRequest (R47) — KHÔNG override. Sửa dùng `editHotel(payload: EditHotelPayload)` (cùng PUT /Edit của base nhưng nhận ĐÚNG kiểu lệnh thật, không ép qua command của form). KHÔNG dùng `create` của base (BE không có /create: hành động Thêm tên `CreateHotel`, GAP G1 của spec) ·
// KHÔNG delete / batchDelete / import (R-02-01-36: không xoá khách sạn; listStandard.exclude: [import]).
// Module CHỈ thêm endpoint riêng của api.yaml mà màn THỰC SỰ gọi: Count (hàng chip trạng thái) · CreateHotel (K77) · CountReferences (M5) · SearchDepartments (ô «Đơn vị / Mã») ·
// GetDefaultRateOptions (hai ô mức mặc định) · ChannelSync (công tắc kênh bán, M6).

import { Injectable } from '@angular/core';
import { HttpClient, HttpContext } from '@angular/common/http';
import { Observable } from 'rxjs';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import { RAW_ERROR } from '@core/http/error.interceptor';
import type { StatusCountRow } from '@ui/status-chips';
import {
  CreateHotelPayload, EditHotelPayload, HotelChannelSyncPayload, HotelCommand, HotelDefaultRateOptionsDTO, HotelDepartmentOptionDTO,
  HotelDTO, HotelReferenceCountDTO,
} from './hotel.model';

@Injectable()
export class HotelService extends BaseCrudService<HotelDTO, HotelCommand> {
  constructor(
    http: HttpClient,
    appClientSettings: AppClientSettings,
    appCommon: AppCommonService,
  ) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/Hotel');
  }

  /**
   * Đếm cho HÀNG CHIP trạng thái (GET /Count, quyền Index): «Tất cả» + Sử dụng + Ngừng sử dụng. Tham số: bộ lọc Mã / Tên / Mã số thuế / Điện thoại / Email đang áp (lớp nền đã bỏ cột chip `status` và phân trang).
   * Lệnh ĐỌC nên dùng pipe mặc định (gọi lại an toàn). Trả về: phong bì có `data` là mảng `{ status: 1 | 0 | null, count }` (BE StatusCountBuilder.BuildBool).
   */
  count(params: Record<string, unknown> = {}): Observable<ApiResponseData<StatusCountRow[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<StatusCountRow[]>>(this.url + '/Count', this.appCommon.getHeaders(params)));
  }

  /**
   * THÊM khách sạn — K77 (POST /CreateHotel, quyền Create RIÊNG; GAP G1: tên action ≠ `Create` của bảng R67). MỘT giao dịch ghi Hotel + ba mức thuế phí + Kho chính + EV-18 (R-02-01-30).
   * Tham số: `payload` CreateHotelCommand (không Status / mức mặc định — máy chủ đặt). Cảnh báo mềm chưa xác nhận ⇒ phong bì Status = false, Field = ConfirmWarnings, Message = mỗi dòng một cảnh báo.
   * Trả về: phong bì có `data` là HotelDTO vừa tạo. GHI ⇒ pipe ghi (KHÔNG retry: tránh tạo trùng).
   */
  createHotel(payload: CreateHotelPayload): Observable<ApiResponseData<HotelDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<HotelDTO>>(this.url + '/CreateHotel', payload));
  }

  /**
   * SỬA khách sạn (PUT /Edit, quyền Edit): PUT thay TOÀN PHẦN ⇒ `payload` là EditHotelCommand ĐỦ mọi trường (api.yaml commands). Cảnh báo mềm / Ngừng sử dụng còn tham chiếu chưa xác nhận ⇒ phong bì Status = false, Field = ConfirmWarnings / ConfirmDeactivate.
   * Tham số: `payload` EditHotelCommand. Trả về: phong bì có `data` là HotelDTO mới nhất. GHI ⇒ pipe ghi (KHÔNG retry).
   */
  editHotel(payload: EditHotelPayload): Observable<ApiResponseData<HotelDTO>> {
    return this.applyMutationPipe(this.http.put<ApiResponseData<HotelDTO>>(this.url + '/Edit', payload));
  }

  /**
   * Đếm bản ghi đang tham chiếu MỘT khách sạn theo từng bảng (GET /CountReferences/{id}, quyền Index; DC-12, R-02-01-37): hộp Sửa gọi TRƯỚC khi hiện M5 (Trạng thái bật → tắt).
   * Tham số: `id` khách sạn. Trả về: phong bì có `data` là mảng `{ tableName, count }` chỉ gồm bảng có count > 0 (rỗng = không còn tham chiếu). Chỉ đọc, không nhật ký.
   */
  countReferences(id: number): Observable<ApiResponseData<HotelReferenceCountDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<HotelReferenceCountDTO[]>>(`${this.url}/CountReferences/${id}`));
  }

  /**
   * Tìm đơn vị (adm.Department) chọn được cho ô «Đơn vị / Mã» (GET /SearchDepartments, quyền Index): mã khác rỗng, Status true, chưa gắn khách sạn nào (đơn vị của chính khách sạn `hotelId` vẫn liệt kê).
   * Tham số: `key` chuỗi tìm theo mã hoặc tên (trống ⇒ đầu danh sách theo Code, tối đa 20 mục); `hotelId` khách sạn đang sửa (bỏ trống khi Thêm). Trả về: phong bì có `data` là mảng `{ code, name, departmentId }`.
   */
  searchDepartments(key: string, hotelId?: number | null): Observable<ApiResponseData<HotelDepartmentOptionDTO[]>> {
    const params: Record<string, unknown> = { key };
    if (hotelId) params['hotelId'] = hotelId;
    return this.applyDefaultPipe(this.http.get<ApiResponseData<HotelDepartmentOptionDTO[]>>(this.url + '/SearchDepartments', this.appCommon.getHeaders(params)));
  }

  /**
   * Địa chỉ gốc để `ct-select-for-api` tự gọi tìm đơn vị (GET, thêm `?key=`): khi Sửa gắn `?hotelId=` để đơn vị của chính khách sạn đang mở vẫn liệt kê (api.yaml SearchDepartments, HotelDepartmentLookupCommand.HotelId).
   * Tham số: `hotelId` khách sạn đang sửa (bỏ trống khi Thêm). Trả về: URL tuyệt đối (Angular nối thêm `&key=…` vào chuỗi truy vấn sẵn có).
   */
  departmentSearchUrl(hotelId?: number | null): string {
    return `${this.url}/SearchDepartments` + (hotelId ? `?hotelId=${hotelId}` : '');
  }

  /**
   * Nạp hai danh sách mức thuế phí mặc định chọn được của MỘT khách sạn (GET /GetDefaultRateOptions/{id}, quyền Detail; `id` = khách sạn ĐANG MỞ, không phải ngữ cảnh khách sạn của vai trò).
   * GAP G10: vai trò thuộc đơn vị CHƯA gán khách sạn bị 400 `HOTEL_NOT_ASSIGNED` ⇒ gắn RAW_ERROR để interceptor KHÔNG toast lỗi chung — nơi gọi tự báo ngắn và vô hiệu hai ô (403 / 500 vẫn do interceptor xử lý như thường).
   * KHÔNG retry (400 do cấu hình, thử lại vô ích). Trả về: phong bì có `data` là `{ serviceCharges, taxRates }`; lỗi HTTP đến nguyên `HttpErrorResponse`.
   */
  getDefaultRateOptions(id: number): Observable<ApiResponseData<HotelDefaultRateOptionsDTO>> {
    const context = new HttpContext().set(RAW_ERROR, true);
    return this.applyMutationPipe(this.http.get<ApiResponseData<HotelDefaultRateOptionsDTO>>(`${this.url}/GetDefaultRateOptions/${id}`, { context }));
  }

  /**
   * Bật / tắt kết nối kênh bán (POST /ChannelSync, quyền ChannelSync RIÊNG; R-02-01-40…42): thay riêng `ChannelSyncEnabled` + `ChannelSyncChangedAt`, KHÔNG đi qua lệnh Sửa. Giá trị bằng giá trị hiện có ⇒ thành công, không ghi gì (NO_CHANGE).
   * Tham số: `payload` HotelChannelSyncCommand (Id · ChannelSyncEnabled · ChannelSyncReason 1–500 ký tự). Trả về: phong bì có `data` là HotelDTO mới nhất. GHI ⇒ pipe ghi (không retry).
   */
  channelSync(payload: HotelChannelSyncPayload): Observable<ApiResponseData<HotelDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<HotelDTO>>(this.url + '/ChannelSync', payload));
  }
}
