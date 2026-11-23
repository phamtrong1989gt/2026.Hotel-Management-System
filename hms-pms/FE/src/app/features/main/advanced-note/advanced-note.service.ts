// advanced-note.service.ts — gen bởi fe-developer (extends BaseCrudService). baseUrl = serverAPI + feDomain.apiPrefix (/api/main) + '/AdvancedNote' (api.yaml baseRoute api/main/AdvancedNote; controller = tên module = entity).
// BaseCrudService CHO SẴN searchPaged · getById · create · edit · delete · batchDelete (R53) — KHÔNG override. Module KHÔNG có Export / ImportTemplate / Import (dev chốt 2026-11-22, model.yaml listStandard.exclude).
// Module CHỈ thêm endpoint riêng của api.yaml mà màn THỰC SỰ gọi: Count (hàng chip trạng thái) · CountReferences (M3 xoá / M4 ngừng sử dụng) · CountReferencesBatch (M6) · BatchActivate · BatchDeactivate.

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
  AdvancedNoteBatchReferenceCountDTO, AdvancedNoteCommand, AdvancedNoteDTO, AdvancedNoteReferenceCountDTO,
} from './advanced-note.model';

@Injectable()
export class AdvancedNoteService extends BaseCrudService<AdvancedNoteDTO, AdvancedNoteCommand> {
  constructor(
    http: HttpClient,
    appClientSettings: AppClientSettings,
    appCommon: AppCommonService,
  ) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/AdvancedNote');
  }

  /**
   * Đếm cho HÀNG CHIP trạng thái (GET /Count, quyền Index): «Tất cả» + Sử dụng + Không sử dụng. Tham số: bộ lọc Mã / Tên / Loại (kể cả cờ `typeUnclassified`) đang áp — lớp nền đã bỏ cột chip `status` và phân trang.
   * Lệnh ĐỌC nên dùng pipe mặc định (gọi lại an toàn). Trả về: phong bì có `data` là mảng `{ status: 1 | 0 | null, count }` (BE StatusCountBuilder.BuildBool).
   */
  count(params: Record<string, unknown> = {}): Observable<ApiResponseData<StatusCountRow[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<StatusCountRow[]>>(this.url + '/Count', this.appCommon.getHeaders(params)));
  }

  /**
   * Đếm bản ghi đang tham chiếu một ghi chú nâng cao theo từng bảng (GET /CountReferences/{id}, quyền Index): M3 gọi trước khi hiện hộp xác nhận xoá, M4 gọi khi Lưu mà Trạng thái bật → tắt.
   * Tham số: `id` ghi chú nâng cao. Trả về: phong bì có `data` là mảng `{ tableName, count }` chỉ gồm bảng có count > 0 (`RoomAdvancedNote`; rỗng = không còn tham chiếu). Chỉ đọc, không nhật ký.
   */
  countReferences(id: number): Observable<ApiResponseData<AdvancedNoteReferenceCountDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<AdvancedNoteReferenceCountDTO[]>>(`${this.url}/CountReferences/${id}`));
  }

  /**
   * Đếm tham chiếu theo TỪNG DÒNG đã chọn (POST /CountReferencesBatch, quyền Index, tối đa 100 Id): nuôi hộp xác nhận chung M6 «Đặt Ngừng sử dụng hàng loạt» (R-01-05-23).
   * Tham số: `ids` Id các dòng đã chọn. Trả về: phong bì có `data` là mảng `{ id, code, name, count }` chỉ gồm dòng ĐANG Sử dụng có count > 0 (rỗng = không bị cản). Chỉ đọc (POST vì thân mang danh sách Id) ⇒ pipe mặc định.
   */
  countReferencesBatch(ids: number[]): Observable<ApiResponseData<AdvancedNoteBatchReferenceCountDTO[]>> {
    const body: BatchActionRequest<unknown> = { selectedIds: ids };
    return this.applyDefaultPipe(this.http.post<ApiResponseData<AdvancedNoteBatchReferenceCountDTO[]>>(`${this.url}/CountReferencesBatch`, body));
  }

  /**
   * Đặt Sử dụng hàng loạt (POST /BatchActivate, quyền Edit; R-01-05-22): bật `Status` từng dòng, dòng đã Sử dụng được bỏ qua. Tham số: `ids` Id các dòng đã chọn; `note` ghi chú (tuỳ chọn).
   * Trả về: phong bì có `data` là BulkResult (kết quả từng dòng) để màn báo cáo qua BulkResultDialog khi có lỗi.
   */
  batchActivate(ids: number[], note?: string): Observable<ApiResponseData<BulkResult>> {
    return this.batchAction('/BatchActivate', { selectedIds: ids, note });
  }

  /**
   * Đặt Ngừng sử dụng hàng loạt (POST /BatchDeactivate, quyền Edit; R-01-05-22): tắt `Status` từng dòng, dòng đã Ngừng sử dụng được bỏ qua. Máy chủ KHÔNG ép cờ xác nhận (api.yaml BatchDeactivate) — bước M6 là của giao diện.
   * Tham số: `ids` Id các dòng đã chọn; `note` ghi chú (tuỳ chọn). Trả về: phong bì có `data` là BulkResult.
   */
  batchDeactivate(ids: number[], note?: string): Observable<ApiResponseData<BulkResult>> {
    return this.batchAction('/BatchDeactivate', { selectedIds: ids, note });
  }
}
