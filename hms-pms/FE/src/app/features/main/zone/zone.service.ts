// zone.service.ts — gen bởi fe-developer (extends BaseCrudService). baseUrl = serverAPI + feDomain.apiPrefix (/api/main) + '/Zone' (api.yaml baseRoute api/main/Zone; controller = tên module = entity).
// BaseCrudService CHO SẴN searchPaged · getById · create · edit · delete · batchDelete (R53) · exportRequest (R47) · importTemplate · importExcel — KHÔNG override.
// Module CHỈ thêm endpoint riêng của api.yaml mà màn THỰC SỰ gọi: Count (hàng chip trạng thái) · CountReferences (M3 xoá / M4 ngừng sử dụng / g-note CHILD_ACTIVE) · CountReferencesBatch (M6) · BatchActivate · BatchDeactivate.
// THEO KHÁCH SẠN (H1, A-83): KHÔNG có tham số HotelId ở bất kỳ hàm nào — khách sạn do máy chủ suy từ vai trò đang dùng; vai trò chưa gắn khách sạn ⇒ 400 HOTEL_NOT_ASSIGNED, Id khách sạn khác ⇒ 403 HOTEL_ACCESS_DENIED
// (hiếm gặp: chỉ khi đổi vai trò sang khách sạn khác mà lưới chưa tải lại — lõi chưa tự tải lại khi `roleContext.changed$`; khi đó lõi đá sang /error, nợ `_pending` interceptor — xem zone.component.ts).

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
  ZoneBatchReferenceCountDTO, ZoneCommand, ZoneDTO, ZoneReferenceCountDTO,
} from './zone.model';

@Injectable()
export class ZoneService extends BaseCrudService<ZoneDTO, ZoneCommand> {
  constructor(
    http: HttpClient,
    appClientSettings: AppClientSettings,
    appCommon: AppCommonService,
  ) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/Zone');
  }

  /**
   * Đếm cho HÀNG CHIP trạng thái (GET /Count, quyền Index): «Tất cả» + Sử dụng + Không sử dụng. Tham số: bộ lọc Mã / Tên / Loại đang áp (lớp nền đã bỏ cột chip `status` và phân trang).
   * Lệnh ĐỌC nên dùng pipe mặc định (gọi lại an toàn). Trả về: phong bì có `data` là mảng `{ status: 1 | 0 | null, count }` (BE StatusCountBuilder.BuildBool).
   */
  count(params: Record<string, unknown> = {}): Observable<ApiResponseData<StatusCountRow[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<StatusCountRow[]>>(this.url + '/Count', this.appCommon.getHeaders(params)));
  }

  /**
   * Đếm bản ghi đang tham chiếu một khu vực theo từng bảng (GET /CountReferences/{id}, quyền Index): M3 gọi trước khi hiện hộp xác nhận xoá, M4 / g-note CHILD_ACTIVE gọi khi Lưu mà Trạng thái bật → tắt.
   * Tham số: `id` khu vực. Trả về: phong bì có `data` là mảng `{ tableName, count, activeCount }` chỉ gồm bảng có count > 0 (`Floor`, `Room`; rỗng = không còn tham chiếu / Id không còn). Id của khách sạn khác ⇒ 403. Chỉ đọc, không nhật ký.
   */
  countReferences(id: number): Observable<ApiResponseData<ZoneReferenceCountDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ZoneReferenceCountDTO[]>>(`${this.url}/CountReferences/${id}`));
  }

  /**
   * Đếm tham chiếu theo TỪNG DÒNG đã chọn (POST /CountReferencesBatch, quyền Index, tối đa 100 Id): nuôi hộp xác nhận chung M6 «Đặt Ngừng sử dụng hàng loạt» (R-02-02-13).
   * Tham số: `ids` Id các dòng đã chọn. Trả về: phong bì có `data` là mảng `{ id, code, name, count, activeCount }` chỉ gồm dòng ĐANG Sử dụng có count > 0 (rỗng = không bị cản); có Id khách sạn khác ⇒ 403 cả lô.
   * Chỉ đọc (POST vì thân mang danh sách Id) ⇒ pipe mặc định.
   */
  countReferencesBatch(ids: number[]): Observable<ApiResponseData<ZoneBatchReferenceCountDTO[]>> {
    const body: BatchActionRequest<unknown> = { selectedIds: ids };
    return this.applyDefaultPipe(this.http.post<ApiResponseData<ZoneBatchReferenceCountDTO[]>>(`${this.url}/CountReferencesBatch`, body));
  }

  /**
   * Đặt Sử dụng hàng loạt (POST /BatchActivate, quyền Edit; R-02-02-15): bật `Status` từng dòng, dòng đã Sử dụng được bỏ qua. Tham số: `ids` Id các dòng đã chọn; `note` ghi chú (tuỳ chọn).
   * Trả về: phong bì có `data` là BulkResult (kết quả từng dòng) để màn báo cáo qua BulkResultDialog khi có lỗi.
   */
  batchActivate(ids: number[], note?: string): Observable<ApiResponseData<BulkResult>> {
    return this.batchAction('/BatchActivate', { selectedIds: ids, note });
  }

  /**
   * Đặt Ngừng sử dụng hàng loạt (POST /BatchDeactivate, quyền Edit; R-02-02-11 / 13): tắt `Status` từng dòng, dòng đã Ngừng sử dụng được bỏ qua; dòng còn tầng / phòng ĐANG Sử dụng bị chặn CHILD_ACTIVE (hiện ở bảng kết quả).
   * Máy chủ KHÔNG ép cờ xác nhận (decisions #9) — bước M6 là của giao diện. Tham số: `ids` Id các dòng đã chọn; `note` ghi chú (tuỳ chọn). Trả về: phong bì có `data` là BulkResult.
   */
  batchDeactivate(ids: number[], note?: string): Observable<ApiResponseData<BulkResult>> {
    return this.batchAction('/BatchDeactivate', { selectedIds: ids, note });
  }
}
