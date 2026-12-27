// warehouse.service.ts — gen bởi fe-developer (extends BaseCrudService). baseUrl = serverAPI + feDomain.apiPrefix (/api/main) + '/Warehouse' (api.yaml baseRoute api/main/Warehouse; controller = tên module = entity).
// BaseCrudService CHO SẴN searchPaged · getById · create · edit · delete · batchDelete (R53) — KHÔNG override. Module KHÔNG Xuất / Nhập Excel (dev chốt 2026-11-22) nên không gọi exportRequest / importTemplate / importExcel.
// Module CHỈ thêm endpoint riêng của api.yaml mà màn THỰC SỰ gọi: Count (hàng chip trạng thái) · CountReferences (M3 xoá / M4 ngừng sử dụng / câu chặn kho xuất của dịch vụ) · CountReferencesBatch (M6) · BatchActivate · BatchDeactivate.
// THEO KHÁCH SẠN (H1, A-83): KHÔNG có tham số HotelId ở bất kỳ hàm nào — khách sạn do máy chủ suy từ vai trò đang dùng; vai trò chưa gắn khách sạn ⇒ 400 HOTEL_NOT_ASSIGNED (interceptor chung toast câu của máy chủ, lưới hiện «Thử lại»);
// dòng của khách sạn khác ⇒ 403 HOTEL_ACCESS_DENIED do `errorInterceptor` lo (toast, KHÔNG sang /error — `INLINE_FORBIDDEN_CODES` mặc định, fe-patterns §B26) ⇒ service KHÔNG nhánh 403 riêng, KHÔNG `RAW_ERROR`.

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
  WarehouseBatchReferenceCountDTO, WarehouseCommand, WarehouseDTO, WarehouseReferenceCountDTO,
} from './warehouse.model';

@Injectable()
export class WarehouseService extends BaseCrudService<WarehouseDTO, WarehouseCommand> {
  constructor(
    http: HttpClient,
    appClientSettings: AppClientSettings,
    appCommon: AppCommonService,
  ) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/Warehouse');
  }

  /**
   * Đếm cho HÀNG CHIP trạng thái (GET /Count, quyền Index): «Tất cả» + Sử dụng + Không sử dụng. Tham số: bộ lọc Mã / Tên đang áp (lớp nền đã bỏ cột chip `isActive` và phân trang).
   * Lệnh ĐỌC nên dùng pipe mặc định (gọi lại an toàn). Trả về: phong bì có `data` là mảng `{ status: 1 | 0 | null, count }` (BE StatusCountBuilder.BuildBool).
   */
  count(params: Record<string, unknown> = {}): Observable<ApiResponseData<StatusCountRow[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<StatusCountRow[]>>(this.url + '/Count', this.appCommon.getHeaders(params)));
  }

  /**
   * Đếm bản ghi đang tham chiếu một kho theo từng bảng (GET /CountReferences/{id}, quyền Index): M3 gọi trước khi hiện hộp xác nhận xoá; M4 / câu chặn kho xuất của dịch vụ gọi khi Lưu mà Trạng thái bật → tắt.
   * Tham số: `id` kho. Trả về: phong bì có `data` là mảng `{ tableName, count, activeCount, activeCodes }` chỉ gồm bảng có count > 0 (`Service`, `TransactionItem`, `StockMovement`, `StockCount`, `StockTransfer`, `StockReceipt`; rỗng = không còn tham chiếu / Id không còn);
   * dòng `Service` mang số dịch vụ đang Sử dụng + ≤ 10 mã. Id của khách sạn khác ⇒ 403. Chỉ đọc, không nhật ký.
   */
  countReferences(id: number): Observable<ApiResponseData<WarehouseReferenceCountDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<WarehouseReferenceCountDTO[]>>(`${this.url}/CountReferences/${id}`));
  }

  /**
   * Đếm tham chiếu theo TỪNG DÒNG đã chọn (POST /CountReferencesBatch, quyền Index, tối đa 100 Id): nuôi hộp xác nhận chung M6 «Đặt Ngừng sử dụng hàng loạt» (R-02-16-12).
   * Tham số: `ids` Id các dòng đã chọn. Trả về: phong bì có `data` là mảng `{ id, code, name, count, activeCount, isMain }` chỉ gồm dòng ĐANG Sử dụng có tham chiếu, là Kho chính hoặc có dịch vụ đang dùng làm kho xuất (rỗng = không bị cản);
   * có Id khách sạn khác ⇒ 403 cả lô. Chỉ đọc (POST vì thân mang danh sách Id) ⇒ pipe mặc định.
   */
  countReferencesBatch(ids: number[]): Observable<ApiResponseData<WarehouseBatchReferenceCountDTO[]>> {
    const body: BatchActionRequest<unknown> = { selectedIds: ids };
    return this.applyDefaultPipe(this.http.post<ApiResponseData<WarehouseBatchReferenceCountDTO[]>>(`${this.url}/CountReferencesBatch`, body));
  }

  /**
   * Đặt Sử dụng hàng loạt (POST /BatchActivate, quyền Edit; R-02-16-13): bật `IsActive` từng dòng, dòng đã Sử dụng được bỏ qua. Tham số: `ids` Id các dòng đã chọn; `note` ghi chú (tuỳ chọn).
   * Trả về: phong bì có `data` là BulkResult (kết quả từng dòng) để màn báo cáo qua BulkResultDialog khi có lỗi.
   */
  batchActivate(ids: number[], note?: string): Observable<ApiResponseData<BulkResult>> {
    return this.batchAction('/BatchActivate', { selectedIds: ids, note });
  }

  /**
   * Đặt Ngừng sử dụng hàng loạt (POST /BatchDeactivate, quyền Edit; R-02-16-8 / 11 / 12): tắt `IsActive` từng dòng, dòng đã Ngừng sử dụng được bỏ qua; Kho chính (MAIN_WAREHOUSE_NO_DEACTIVATE) và kho xuất của dịch vụ đang Sử dụng
   * (USED_BY_ACTIVE_SERVICE) bị chặn từng dòng, hiện ở bảng kết quả. Máy chủ KHÔNG ép cờ xác nhận (decisions.md #13) — bước M6 là của giao diện. Tham số: `ids` Id các dòng đã chọn; `note` ghi chú (tuỳ chọn). Trả về: phong bì có `data` là BulkResult.
   */
  batchDeactivate(ids: number[], note?: string): Observable<ApiResponseData<BulkResult>> {
    return this.batchAction('/BatchDeactivate', { selectedIds: ids, note });
  }
}
