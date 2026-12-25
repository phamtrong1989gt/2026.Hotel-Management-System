// floor.service.ts — gen bởi fe-developer (extends BaseCrudService). baseUrl = serverAPI + feDomain.apiPrefix (/api/main) + '/Floor' (api.yaml baseRoute api/main/Floor; controller = tên module = entity).
// BaseCrudService CHO SẴN searchPaged · getById · create · edit · delete · batchDelete (R53) — KHÔNG override. KHÔNG Xuất / Nhập Excel (dev chốt 2026-11-22) ⇒ không `exportRequest` / `importTemplate` / `importExcel`.
// Module CHỈ thêm endpoint riêng của api.yaml mà màn THỰC SỰ gọi: Count (hàng chip trạng thái) · GetNextOrder (Thứ tự điền sẵn THEO KHU VỰC, M2 chế độ Thêm) · SearchActiveZones (ô chọn Khu vực của hộp Thêm; ô LỌC ở tiêu đề cột gọi
// SearchZones qua g-cell-find, không qua service) · CountReferences (M3 xoá / M4 ngừng sử dụng) · CountReferencesBatch (M6) · BatchActivate · BatchDeactivate.
// THEO KHÁCH SẠN (H1, A-83): KHÔNG có tham số HotelId ở bất kỳ hàm nào — khách sạn do máy chủ suy từ vai trò đang dùng; vai trò chưa gắn khách sạn ⇒ 400 HOTEL_NOT_ASSIGNED (interceptor chung toast câu của máy chủ);
// Id khách sạn khác ⇒ 403 HOTEL_ACCESS_DENIED do `errorInterceptor` xử lý (token INLINE_FORBIDDEN_CODES mặc định, fe-patterns §B26) — service KHÔNG có nhánh 403 riêng và KHÔNG gắn RAW_ERROR.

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
  FloorBatchReferenceCountDTO, FloorCommand, FloorDTO, FloorNextOrderDTO, FloorReferenceCountDTO, FloorZoneOptionDTO,
} from './floor.model';

@Injectable()
export class FloorService extends BaseCrudService<FloorDTO, FloorCommand> {
  constructor(
    http: HttpClient,
    appClientSettings: AppClientSettings,
    appCommon: AppCommonService,
  ) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/Floor');
  }

  /**
   * Địa chỉ gốc để `ct-select-for-api` của hộp THÊM tự gọi tìm khu vực (GET, Angular nối `?key=…`): CHỈ khu vực đang Sử dụng của khách sạn đang làm việc (api.yaml SearchActiveZones, R-02-03-11).
   * Trả về: URL tuyệt đối.
   */
  get activeZoneSearchUrl(): string {
    return `${this.url}/SearchActiveZones`;
  }

  /**
   * Đếm cho HÀNG CHIP trạng thái (GET /Count, quyền Index): «Tất cả» + Sử dụng + Không sử dụng. Tham số: bộ lọc Khu vực / Mã / Tên đang áp (lớp nền đã bỏ cột chip `status` và phân trang).
   * Lệnh ĐỌC nên dùng pipe mặc định (gọi lại an toàn). Trả về: phong bì có `data` là mảng `{ status: 1 | 0 | null, count }` (BE StatusCountBuilder.BuildBool).
   */
  count(params: Record<string, unknown> = {}): Observable<ApiResponseData<StatusCountRow[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<StatusCountRow[]>>(this.url + '/Count', this.appCommon.getHeaders(params)));
  }

  /**
   * Lấy Thứ tự điền sẵn của hộp THÊM (GET /GetNextOrder?zoneId=, quyền Index; R-02-03-9): Order lớn nhất của MỌI tầng CÙNG KHU VỰC (kể cả Ngừng sử dụng) + 1; khu vực chưa có tầng ⇒ 1; lớn nhất = 9999 ⇒ 9999.
   * Chỉ ĐỌC, không tự tăng khi lưu; hộp Sửa KHÔNG gọi. Tham số: `zoneId` khu vực đang chọn (khu vực của khách sạn khác ⇒ 403). Trả về: phong bì có `data` là `{ order }`.
   */
  getNextOrder(zoneId: number): Observable<ApiResponseData<FloorNextOrderDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<FloorNextOrderDTO>>(this.url + '/GetNextOrder', this.appCommon.getHeaders({ zoneId })));
  }

  /**
   * Nạp danh sách khu vực ĐANG Sử dụng ban đầu cho ô chọn Khu vực của hộp THÊM (GET /SearchActiveZones, quyền Index): tối đa 20 mục theo Mã; `key` rỗng ⇒ đầu danh sách. Tham số: `key` chuỗi tìm theo mã / tên (≤ 100 ký tự).
   * Trả về: phong bì có `data` là mảng `{ id, code, name, displayName }`.
   */
  searchActiveZones(key = ''): Observable<ApiResponseData<FloorZoneOptionDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<FloorZoneOptionDTO[]>>(this.url + '/SearchActiveZones', this.appCommon.getHeaders({ key })));
  }

  /**
   * Nạp MỌI khu vực của khách sạn (kể cả đã ngừng) cho ô lọc cột Khu vực ở tiêu đề (GET /SearchZones, quyền Index): tối đa 20 mục theo Mã; `key` rỗng ⇒ đầu danh sách (dev 2026-12-24 chốt review UX S7: ô lọc nạp sẵn khi mở màn).
   * Trả về: phong bì có `data` là mảng `{ id, code, name, displayName }`. Lệnh ĐỌC nên dùng pipe mặc định.
   */
  searchZones(key = ''): Observable<ApiResponseData<FloorZoneOptionDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<FloorZoneOptionDTO[]>>(this.url + '/SearchZones', this.appCommon.getHeaders({ key })));
  }

  /**
   * Đếm bản ghi đang tham chiếu một tầng theo từng bảng (GET /CountReferences/{id}, quyền Index): M3 gọi trước khi hiện hộp xác nhận xoá, M4 gọi khi Lưu mà Trạng thái bật → tắt.
   * Tham số: `id` tầng. Trả về: phong bì có `data` là mảng `{ tableName, count, activeCount }` chỉ gồm bảng có count > 0 (theo DDL chỉ `Room`; `activeCount` = số phòng đang Sử dụng; rỗng = không còn tham chiếu / Id không còn).
   * Id của khách sạn khác ⇒ 403. Chỉ đọc, không nhật ký.
   */
  countReferences(id: number): Observable<ApiResponseData<FloorReferenceCountDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<FloorReferenceCountDTO[]>>(`${this.url}/CountReferences/${id}`));
  }

  /**
   * Đếm tham chiếu theo TỪNG DÒNG đã chọn (POST /CountReferencesBatch, quyền Index, tối đa 100 Id): nuôi hộp xác nhận chung M6 «Đặt Ngừng sử dụng hàng loạt» (R-02-03-13).
   * Tham số: `ids` Id các dòng đã chọn. Trả về: phong bì có `data` là mảng `{ id, code, name, count, activeRoomCount }` chỉ gồm dòng ĐANG Sử dụng có count > 0 (rỗng = không bị cản); có Id khách sạn khác ⇒ 403 cả lô.
   * Chỉ đọc (POST vì thân mang danh sách Id) ⇒ pipe mặc định.
   */
  countReferencesBatch(ids: number[]): Observable<ApiResponseData<FloorBatchReferenceCountDTO[]>> {
    const body: BatchActionRequest<unknown> = { selectedIds: ids };
    return this.applyDefaultPipe(this.http.post<ApiResponseData<FloorBatchReferenceCountDTO[]>>(`${this.url}/CountReferencesBatch`, body));
  }

  /**
   * Đặt Sử dụng hàng loạt (POST /BatchActivate, quyền Edit; R-02-03-11 / 15): bật `Status` từng dòng, dòng đã Sử dụng được bỏ qua; dòng dưới khu vực đang Ngừng sử dụng bị chặn PARENT_INACTIVE THEO DÒNG (hiện ở bảng kết quả).
   * Tham số: `ids` Id các dòng đã chọn; `note` ghi chú (tuỳ chọn). Trả về: phong bì có `data` là BulkResult (kết quả từng dòng) để màn báo cáo qua BulkResultDialog khi có lỗi.
   */
  batchActivate(ids: number[], note?: string): Observable<ApiResponseData<BulkResult>> {
    return this.batchAction('/BatchActivate', { selectedIds: ids, note });
  }

  /**
   * Đặt Ngừng sử dụng hàng loạt (POST /BatchDeactivate, quyền Edit; R-02-03-12 / 13): tắt `Status` từng dòng, dòng đã Ngừng sử dụng được bỏ qua; dòng còn phòng ĐANG Sử dụng bị chặn CHILD_ACTIVE (hiện ở bảng kết quả).
   * Máy chủ KHÔNG ép cờ xác nhận (decisions #10) — bước M6 là của giao diện. Tham số: `ids` Id các dòng đã chọn; `note` ghi chú (tuỳ chọn). Trả về: phong bì có `data` là BulkResult.
   */
  batchDeactivate(ids: number[], note?: string): Observable<ApiResponseData<BulkResult>> {
    return this.batchAction('/BatchDeactivate', { selectedIds: ids, note });
  }
}
