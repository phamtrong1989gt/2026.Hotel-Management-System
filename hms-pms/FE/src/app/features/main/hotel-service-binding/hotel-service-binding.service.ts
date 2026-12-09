// hotel-service-binding.service.ts — gen bởi fe-developer (extends BaseCrudService). baseUrl = serverAPI + feDomain.apiPrefix (/api/main) + '/HotelServiceBinding' (api.yaml baseRoute api/main/HotelServiceBinding; controller = tên module).
// Module này KHÔNG có CRUD theo `id` (bảng khoá `(HotelId, BindingCode)`, KHÔNG cột Id) nên KHÔNG dùng `searchPaged` / `getById` / `create` / `edit` / `delete` của BaseCrudService: bảng sáu dòng đọc bằng GetBindings, gán / đổi bằng SaveBinding, bỏ gán bằng DeleteBinding.
// `hotelId` ở các hàm dưới là LỰA CHỌN của ô lọc Khách sạn (A-88), KHÔNG phải giá trị tin cậy: máy chủ kiểm thuộc tập khách sạn được phép, khác ⇒ 403 `HOTEL_ACCESS_DENIED` do `errorInterceptor` xử lý (fe-patterns §B26) — service KHÔNG có nhánh 403 riêng
// và KHÔNG gắn RAW_ERROR. Vai trò thuộc đơn vị CHƯA gắn khách sạn ⇒ 400 `HOTEL_NOT_ASSIGNED` (interceptor chung toast câu của máy chủ).

import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import { DeleteHotelServiceBindingParams, EligibleServiceOptionDTO, HotelOptionDTO, HotelServiceBindingCommand, HotelServiceBindingDTO, SaveHotelServiceBindingPayload } from './hotel-service-binding.model';

@Injectable()
export class HotelServiceBindingService extends BaseCrudService<HotelServiceBindingDTO, HotelServiceBindingCommand> {
  constructor(
    http: HttpClient,
    appClientSettings: AppClientSettings,
    appCommon: AppCommonService,
  ) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/HotelServiceBinding');
  }

  /** Địa chỉ gốc để `ct-select-for-api` của ô lọc Khách sạn tự gọi tìm (GET, Angular nối `?key=…`; máy chủ bỏ qua `key` và trả các khách sạn ĐƯỢC PHÉP). Trả về: URL tuyệt đối. */
  get hotelSearchUrl(): string {
    return `${this.url}/SearchHotels`;
  }

  /**
   * Địa chỉ gốc để `ct-select-for-api` của ô Dịch vụ tự gọi tìm (GET; Angular nối `&key=…` vì URL đã có `?`): dịch vụ ĐỦ ĐIỀU KIỆN gán cho mã `bindingCode` (R-02-12-10). Tham số: `bindingCode` mã đang Gán / Đổi;
   * `hotelId` khách sạn đang chọn (null ⇒ máy chủ dùng khách sạn của vai trò). Trả về: URL tuyệt đối kèm `bindingCode` (+ `hotelId`).
   */
  eligibleServiceSearchUrl(bindingCode: string, hotelId: number | null): string {
    const query = new URLSearchParams({ bindingCode });
    if (hotelId !== null) query.set('hotelId', String(hotelId));
    return `${this.url}/SearchEligibleServices?${query.toString()}`;
  }

  /**
   * Đọc bảng SÁU dòng cố định (GET /GetBindings, quyền Index; R-02-12-19): đúng thứ tự ROOM_DAY · ROOM_HOUR · EAL_IN · EAL_OUT · CANCEL_FEE · COMPENSATION, dòng chưa gán có `serviceId` null. Tham số: `hotelId` lựa chọn của ô lọc
   * (null / bỏ trống ⇒ khách sạn của vai trò); ngoài tập được phép ⇒ 403. Lệnh ĐỌC nên dùng pipe mặc định. Trả về: phong bì có `data` là mảng `HotelServiceBindingDTO`.
   */
  getBindings(hotelId: number | null): Observable<ApiResponseData<HotelServiceBindingDTO[]>> {
    const params: Record<string, unknown> = hotelId === null ? {} : { hotelId };
    return this.applyDefaultPipe(this.http.get<ApiResponseData<HotelServiceBindingDTO[]>>(this.url + '/GetBindings', this.appCommon.getHeaders(params)));
  }

  /** Nạp danh sách khách sạn ĐƯỢC PHÉP cho ô lọc (GET /SearchHotels, quyền Index; A-88): hiện CHỈ khách sạn của vai trò (H1 / A-83; Q-75 mở). Trả về: phong bì có `data` là mảng `{ id, code, name, displayName, isCurrent }`. */
  searchHotels(): Observable<ApiResponseData<HotelOptionDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<HotelOptionDTO[]>>(this.url + '/SearchHotels'));
  }

  /**
   * Nạp danh sách dịch vụ ĐỦ ĐIỀU KIỆN cho một mã (GET /SearchEligibleServices, quyền Index; ≤ 50 mục theo Mã): mỗi mục kèm Giá · Thuế · Phí · IsNET để xem trước (R-02-12-13). Tham số: `bindingCode` (bắt buộc); `hotelId`; `key` từ khoá Mã / Tên.
   * Trả về: phong bì có `data` là mảng `EligibleServiceOptionDTO`.
   */
  searchEligibleServices(bindingCode: string, hotelId: number | null, key = ''): Observable<ApiResponseData<EligibleServiceOptionDTO[]>> {
    const params: Record<string, unknown> = hotelId === null ? { bindingCode, key } : { bindingCode, hotelId, key };
    return this.applyDefaultPipe(this.http.get<ApiResponseData<EligibleServiceOptionDTO[]>>(this.url + '/SearchEligibleServices', this.appCommon.getHeaders(params)));
  }

  /**
   * Gán (dòng chưa gán) hoặc Đổi (dòng đã gán) dịch vụ cho một mã (POST /SaveBinding, quyền Edit): MỘT lệnh; máy chủ kiểm lại R-02-12-2…8 (REQUIRED · BINDING_CODE_INVALID · SERVICE_NOT_ELIGIBLE · SERVICE_BILL_ITEMS · SERVICE_DISCOUNT ·
   * SERVICE_ISNET_REQUIRED · SERVICE_ALREADY_BOUND · HOTEL_MISMATCH ⇒ 403) và ghi nhật ký; chọn lại chính dịch vụ đang gán ⇒ không đổi, không nhật ký. LỆNH GHI ⇒ pipe không retry. Tham số: `payload` thân đã dựng (`buildSavePayload`).
   * Trả về: phong bì có `data` là dòng mới `HotelServiceBindingDTO`.
   */
  saveBinding(payload: SaveHotelServiceBindingPayload): Observable<ApiResponseData<HotelServiceBindingDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<HotelServiceBindingDTO>>(this.url + '/SaveBinding', payload));
  }

  /**
   * Bỏ gán một mã (DELETE /DeleteBinding/{bindingCode}, quyền Delete; R-02-12-16): xoá dòng + nhật ký; dòng không còn ⇒ «Dữ liệu không tồn tại». Hộp xác nhận nêu hậu quả của mã là bước giao diện. LỆNH GHI ⇒ pipe không retry.
   * Tham số: `bindingCode` mã cần bỏ gán; `params` = `deleteParamsOf(hotelId chụp lúc bấm, dịch vụ đang thấy)` (A-142: lệch ⇒ ERR-STATE). Trả về: phong bì có `data` là dòng đã bỏ gán.
   */
  deleteBinding(bindingCode: string, params: DeleteHotelServiceBindingParams): Observable<ApiResponseData<HotelServiceBindingDTO>> {
    return this.applyMutationPipe(this.http.delete<ApiResponseData<HotelServiceBindingDTO>>(`${this.url}/DeleteBinding/${encodeURIComponent(bindingCode)}`, this.appCommon.getHeaders(params)));
  }
}
