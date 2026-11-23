// partner-group.service.ts — gen bởi fe-developer (extends BaseCrudService). baseUrl = serverAPI + feDomain.apiPrefix (/api/main) + '/PartnerGroup' (api.yaml baseRoute api/main/PartnerGroup; controller = tên module = entity).
// BaseCrudService CHO SẴN searchPaged · getById · create · edit · delete · batchDelete (R53) · exportRequest (R47) · importTemplate · importExcel — KHÔNG override.
// Module CHỈ thêm endpoint riêng của api.yaml mà màn THỰC SỰ gọi: Count (hàng chip trạng thái) · SearchHotels (nhớ khách sạn của vai trò + tên khách sạn đang xem) · CountReferences (G3 xoá) · CountReferencesBatch (đếm trước xoá hàng loạt)
// · BatchActivate · BatchDeactivate. KHÔNG đếm cho Ngừng sử dụng (R-03-01-12).
// THEO KHÁCH SẠN (H1, A-83): khách sạn GHI do máy chủ suy từ vai trò; tham số `hotelId` chỉ là khách sạn đang XEM (đọc chéo CHỈ-ĐỌC — R-03-01-2). Vai trò chưa gắn khách sạn ⇒ 400 HOTEL_NOT_ASSIGNED; Id khách sạn khác ⇒ 403.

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
  PartnerGroupBatchReferenceCountDTO, PartnerGroupCommand, PartnerGroupDTO, PartnerGroupHotelOption, PartnerGroupReferenceCountDTO,
} from './partner-group.model';

@Injectable()
export class PartnerGroupService extends BaseCrudService<PartnerGroupDTO, PartnerGroupCommand> {
  constructor(
    http: HttpClient,
    appClientSettings: AppClientSettings,
    appCommon: AppCommonService,
  ) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/PartnerGroup');
  }

  /**
   * Đếm cho HÀNG CHIP trạng thái (GET /Count, quyền Index): «Tất cả» + Sử dụng + Không sử dụng. Tham số: bộ lọc Khách sạn / Mã / Tên / Nhóm OTA đang áp (lớp nền đã bỏ cột chip `status` và phân trang).
   * Lệnh ĐỌC nên dùng pipe mặc định (gọi lại an toàn). Trả về: phong bì có `data` là mảng `{ status: 1 | 0 | null, count }` (BE StatusCountBuilder.BuildBool).
   */
  count(params: Record<string, unknown> = {}): Observable<ApiResponseData<StatusCountRow[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<StatusCountRow[]>>(this.url + '/Count', this.appCommon.getHeaders(params)));
  }

  /**
   * Danh sách khách sạn của ô lọc (GET /SearchHotels?key=, quyền Index; VW-07): mọi khách sạn đang Sử dụng + khách sạn của vai trò (`isCurrent`), tối đa 10 mục. Màn gọi MỘT lần lúc mở (key trống) để biết khách sạn của vai trò
   * ⇒ quyết chế độ CHỈ ĐỌC khi ô lọc chọn khách sạn khác. Tham số: `key` từ khoá Mã / Tên (trống = 10 mục đầu). Trả về: phong bì có `data` là mảng khách sạn.
   */
  searchHotels(key = ''): Observable<ApiResponseData<PartnerGroupHotelOption[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<PartnerGroupHotelOption[]>>(this.url + '/SearchHotels', this.appCommon.getHeaders({ key })));
  }

  /**
   * Đếm bản ghi đang tham chiếu một nhóm theo từng bảng (GET /CountReferences/{id}, quyền Index): G3 gọi trước khi hiện hộp xác nhận xoá (R-03-01-13).
   * Tham số: `id` nhóm. Trả về: phong bì có `data` là mảng `{ tableName, count }` chỉ gồm bảng có count > 0 (rỗng = không còn tham chiếu / Id không còn). Id của khách sạn khác ⇒ 403. Chỉ đọc ⇒ pipe mặc định.
   */
  countReferences(id: number): Observable<ApiResponseData<PartnerGroupReferenceCountDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<PartnerGroupReferenceCountDTO[]>>(`${this.url}/CountReferences/${id}`));
  }

  /**
   * Đếm tham chiếu theo TỪNG DÒNG đã chọn (POST /CountReferencesBatch, quyền Index, tối đa 100 Id): nuôi hộp đếm-trước của «Xoá hàng loạt» (recipe B24).
   * Tham số: `ids` Id các dòng đã chọn. Trả về: phong bì có `data` là mảng `{ id, code, name, count }` chỉ gồm dòng có count > 0 (rỗng = không bị cản); có Id khách sạn khác ⇒ 403 cả lô.
   * Chỉ đọc (POST vì thân mang danh sách Id) ⇒ pipe mặc định.
   */
  countReferencesBatch(ids: number[]): Observable<ApiResponseData<PartnerGroupBatchReferenceCountDTO[]>> {
    const body: BatchActionRequest<unknown> = { selectedIds: ids };
    return this.applyDefaultPipe(this.http.post<ApiResponseData<PartnerGroupBatchReferenceCountDTO[]>>(`${this.url}/CountReferencesBatch`, body));
  }

  /**
   * Đặt Sử dụng hàng loạt (POST /BatchActivate, quyền Edit; R-03-01-10): bật `Status` từng dòng, dòng đã Sử dụng được bỏ qua. Tham số: `ids` Id các dòng đã chọn; `note` ghi chú (tuỳ chọn).
   * Trả về: phong bì có `data` là BulkResult (kết quả từng dòng) để màn báo cáo qua BulkResultDialog khi có lỗi.
   */
  batchActivate(ids: number[], note?: string): Observable<ApiResponseData<BulkResult>> {
    return this.batchAction('/BatchActivate', { selectedIds: ids, note });
  }

  /**
   * Đặt Ngừng sử dụng hàng loạt (POST /BatchDeactivate, quyền Edit; R-03-01-12): tắt `Status` từng dòng, dòng đã Ngừng sử dụng được bỏ qua; KHÔNG chặn, KHÔNG đếm tham chiếu. Tham số: `ids` Id các dòng đã chọn; `note` ghi chú (tuỳ chọn).
   * Trả về: phong bì có `data` là BulkResult.
   */
  batchDeactivate(ids: number[], note?: string): Observable<ApiResponseData<BulkResult>> {
    return this.batchAction('/BatchDeactivate', { selectedIds: ids, note });
  }
}
