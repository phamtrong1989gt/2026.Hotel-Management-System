// guest-class.service.ts — gen bởi fe-developer (extends BaseCrudService). baseUrl = serverAPI + feDomain.apiPrefix (/api/main) + '/GuestClass' (api.yaml baseRoute api/main/GuestClass).
// BaseCrudService CHO SẴN searchPaged · getById · create · edit · delete (đúng 5 endpoint chuẩn của api.yaml — KHÔNG Export / Import / BatchDelete, UI-01-02-2).
// Module CHỈ thêm hai endpoint riêng của api.yaml mà màn THỰC SỰ gọi: Count (hàng chip trạng thái) và CountReferences (M3 xoá / M4 ngừng sử dụng).

import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import type { StatusCountRow } from '@ui/status-chips';
import { GuestClassCommand, GuestClassDTO, GuestClassReferenceCountDTO } from './guest-class.model';

@Injectable()
export class GuestClassService extends BaseCrudService<GuestClassDTO, GuestClassCommand> {
  constructor(
    http: HttpClient,
    appClientSettings: AppClientSettings,
    appCommon: AppCommonService,
  ) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/GuestClass');
  }

  /**
   * Đếm cho HÀNG CHIP trạng thái (GET /Count, quyền Index): «Tất cả» + Sử dụng + Không sử dụng. Tham số: bộ lọc Mã / Tên đang áp (lớp nền đã bỏ cột chip `status` và phân trang).
   * Lệnh ĐỌC nên dùng pipe mặc định (gọi lại an toàn). Trả về: phong bì có `data` là mảng `{ status: 1 | 0 | null, count }` (BE StatusCountBuilder.BuildBool).
   */
  count(params: Record<string, unknown> = {}): Observable<ApiResponseData<StatusCountRow[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<StatusCountRow[]>>(this.url + '/Count', this.appCommon.getHeaders(params)));
  }

  /**
   * Đếm bản ghi đang tham chiếu một hạng khách theo từng bảng (GET /CountReferences/{id}, quyền Index): M3 gọi trước khi hiện hộp xác nhận xoá, M4 gọi khi Lưu mà Trạng thái bật → tắt.
   * Tham số: `id` hạng khách. Trả về: phong bì có `data` là mảng `{ tableName, count }` chỉ gồm bảng có count > 0 (rỗng = không còn tham chiếu). Chỉ đọc, không nhật ký.
   */
  countReferences(id: number): Observable<ApiResponseData<GuestClassReferenceCountDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<GuestClassReferenceCountDTO[]>>(`${this.url}/CountReferences/${id}`));
  }
}
