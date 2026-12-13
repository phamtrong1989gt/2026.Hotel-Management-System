// hotel-service-binding.service.ts — gen bởi fe-developer (extends BaseCrudService). baseUrl = serverAPI + feDomain.apiPrefix (/api/main) + '/HotelServiceBinding' (api.yaml baseRoute api/main/HotelServiceBinding; controller = tên module).
// Module này KHÔNG có CRUD theo `id` (bảng khoá `(HotelId, BindingCode)`, KHÔNG cột Id) nên KHÔNG dùng `searchPaged` / `getById` / `create` / `edit` / `delete` của BaseCrudService: bảng sáu dòng đọc bằng GetBindings, gán / đổi bằng SaveBinding, bỏ gán bằng DeleteBinding.
// KHÔNG hàm nào gửi `hotelId` (dev 2026-12-13, decisions #13): khách sạn = đơn vị của vai trò, máy chủ tự suy. Vai trò thuộc đơn vị CHƯA gắn khách sạn ⇒ 400 `HOTEL_NOT_ASSIGNED` (interceptor chung toast câu của máy chủ).

import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import { DeleteHotelServiceBindingParams, EligibleServiceOptionDTO, HotelServiceBindingCommand, HotelServiceBindingDTO, SaveHotelServiceBindingPayload } from './hotel-service-binding.model';

@Injectable()
export class HotelServiceBindingService extends BaseCrudService<HotelServiceBindingDTO, HotelServiceBindingCommand> {
  constructor(
    http: HttpClient,
    appClientSettings: AppClientSettings,
    appCommon: AppCommonService,
  ) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/HotelServiceBinding');
  }

  /**
   * Đọc bảng BẢY dòng cố định (GET /GetBindings, quyền Index; R-02-12-19) của khách sạn của vai trò: đúng thứ tự ROOM_DAY · ROOM_HOUR · EAL_IN · EAL_OUT · CANCEL_FEE · COMPENSATION · DEPOSIT, dòng chưa gán có `serviceId` null.
   * Lệnh ĐỌC nên dùng pipe mặc định. Trả về: phong bì có `data` là mảng `HotelServiceBindingDTO`.
   */
  getBindings(): Observable<ApiResponseData<HotelServiceBindingDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<HotelServiceBindingDTO[]>>(this.url + '/GetBindings'));
  }

  /**
   * Nạp danh sách dịch vụ ĐỦ ĐIỀU KIỆN cho một mã (GET /SearchEligibleServices, quyền Index; ≤ 500 mục theo Mã): mỗi mục kèm Loại · Giá · Thuế · Phí · IsNET cho bảng chọn (R-02-12-13); bảng tự lọc theo tên + loại. Tham số: `bindingCode` (bắt buộc).
   * Trả về: phong bì có `data` là mảng `EligibleServiceOptionDTO`.
   */
  searchEligibleServices(bindingCode: string): Observable<ApiResponseData<EligibleServiceOptionDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<EligibleServiceOptionDTO[]>>(this.url + '/SearchEligibleServices', this.appCommon.getHeaders({ bindingCode })));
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
   * Tham số: `bindingCode` mã cần bỏ gán; `params` = `deleteParamsOf(dịch vụ đang thấy)` (A-142: lệch ⇒ ERR-STATE). Trả về: phong bì có `data` là dòng đã bỏ gán.
   */
  deleteBinding(bindingCode: string, params: DeleteHotelServiceBindingParams): Observable<ApiResponseData<HotelServiceBindingDTO>> {
    return this.applyMutationPipe(this.http.delete<ApiResponseData<HotelServiceBindingDTO>>(`${this.url}/DeleteBinding/${encodeURIComponent(bindingCode)}`, this.appCommon.getHeaders(params)));
  }
}
