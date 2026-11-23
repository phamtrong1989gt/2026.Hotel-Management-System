// service-type.service.ts — gen bởi fe-developer (extends BaseCrudService). baseUrl = serverAPI + feDomain.apiPrefix (/api/main) + '/ServiceType' (api.yaml baseRoute api/main/ServiceType; controller = tên module = entity).
// BaseCrudService CHO SẴN searchPaged · getById · create · edit · delete · batchDelete (R53) · exportRequest (R47) · importTemplate · importExcel — KHÔNG override.
// Module CHỈ thêm endpoint riêng của api.yaml mà màn THỰC SỰ gọi: Count (hàng chip trạng thái) · CountReferences (khoá ba ô khi sửa, M3 xoá, M4 ngừng sử dụng) · CountReferencesBatch (M6) · BatchActivate · BatchDeactivate.
// Lỗi mã khách sạn (HOTEL_NOT_ASSIGNED …) KHÔNG xử lý ở đây: dùng `searchPaged` của lớp nền như Zone / RoomType — interceptor chung toast câu của máy chủ, lưới hiện «Thử lại» (xem service-type.component.ts).

import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import { BatchActionRequest } from '@core/models/batch-action.model';
import { BulkResult } from '@core/models/bulk-result.model';
import type { StatusCountRow } from '@ui/status-chips';
import {
  ServiceTypeBatchReferenceCountDTO, ServiceTypeCommand, ServiceTypeDTO, ServiceTypeReferenceCountDTO,
} from './service-type.model';

@Injectable()
export class ServiceTypeService extends BaseCrudService<ServiceTypeDTO, ServiceTypeCommand> {
  constructor(
    http: HttpClient,
    appClientSettings: AppClientSettings,
    appCommon: AppCommonService,
  ) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/ServiceType');
  }

  /**
   * Đếm cho HÀNG CHIP trạng thái (GET /Count, quyền Index): «Tất cả» + Sử dụng + Không sử dụng. Tham số: bộ lọc Mã / Tên / Bản chất đang áp (lớp nền đã bỏ cột chip `status` và phân trang).
   * Lệnh ĐỌC nên dùng pipe mặc định (gọi lại an toàn). Trả về: phong bì có `data` là mảng `{ status: 1 | 0 | null, count }` (BE StatusCountBuilder.BuildBool).
   */
  count(params: Record<string, unknown> = {}): Observable<ApiResponseData<StatusCountRow[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<StatusCountRow[]>>(this.url + '/Count', this.appCommon.getHeaders(params)));
  }

  /**
   * Đếm dịch vụ đang tham chiếu một loại dịch vụ theo từng bảng (GET /CountReferences/{id}, quyền Index): hộp Sửa gọi NGAY khi mở (cùng lúc GetById) để khoá ba ô Bản chất · Gắn phòng · Loại thanh toán;
   * M3 gọi trước khi hiện xác nhận xoá; M4 gọi khi Lưu mà Trạng thái bật → tắt. Tham số: `id` loại dịch vụ. Trả về: phong bì có `data` là mảng `{ tableName, count, activeCount }` chỉ gồm bảng có count > 0
   * (`Service`; rỗng = không bị cản). Chỉ đọc, không nhật ký.
   */
  countReferences(id: number): Observable<ApiResponseData<ServiceTypeReferenceCountDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ServiceTypeReferenceCountDTO[]>>(`${this.url}/CountReferences/${id}`));
  }

  /**
   * Đếm tham chiếu theo TỪNG DÒNG đã chọn (POST /CountReferencesBatch, quyền Index, tối đa 100 Id): nuôi hộp xác nhận chung M6 «Đặt Ngừng sử dụng hàng loạt» (R-02-09-16/17).
   * Tham số: `ids` Id các dòng đã chọn. Trả về: phong bì có `data` là mảng `{ id, code, name, count, activeCount }` chỉ gồm dòng ĐANG Sử dụng có count > 0 (rỗng = không bị cản). Chỉ đọc (POST vì thân mang danh sách Id) ⇒ pipe mặc định.
   */
  countReferencesBatch(ids: number[]): Observable<ApiResponseData<ServiceTypeBatchReferenceCountDTO[]>> {
    const body: BatchActionRequest<unknown> = { selectedIds: ids };
    return this.applyDefaultPipe(this.http.post<ApiResponseData<ServiceTypeBatchReferenceCountDTO[]>>(`${this.url}/CountReferencesBatch`, body));
  }

  /**
   * Đặt Sử dụng hàng loạt (POST /BatchActivate, quyền Edit; R-02-09-18): bật `Status` từng dòng, KHÔNG điều kiện cha, dòng đã Sử dụng được bỏ qua. Tham số: `ids` Id các dòng đã chọn; `note` ghi chú (tuỳ chọn).
   * Trả về: phong bì có `data` là BulkResult (kết quả từng dòng) để màn báo cáo qua BulkResultDialog khi có lỗi.
   */
  batchActivate(ids: number[], note?: string): Observable<ApiResponseData<BulkResult>> {
    return this.batchAction('/BatchActivate', { selectedIds: ids, note });
  }

  /**
   * Đặt Ngừng sử dụng hàng loạt (POST /BatchDeactivate, quyền Edit; R-02-09-16): tắt `Status` từng dòng, dòng đã Ngừng sử dụng được bỏ qua, dòng còn dịch vụ ĐANG Sử dụng bị máy chủ chặn riêng (HAS_ACTIVE_CHILD).
   * Máy chủ KHÔNG ép cờ xác nhận (decisions #6) — bước M6 là của giao diện. Tham số: `ids` Id các dòng đã chọn; `note` ghi chú (tuỳ chọn). Trả về: phong bì có `data` là BulkResult.
   */
  batchDeactivate(ids: number[], note?: string): Observable<ApiResponseData<BulkResult>> {
    return this.batchAction('/BatchDeactivate', { selectedIds: ids, note });
  }
}
