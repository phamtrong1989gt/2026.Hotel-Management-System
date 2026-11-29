// partner.service.ts — extends BaseCrudService. baseUrl = serverAPI + feDomain.apiPrefix (/api/main) + '/Partner' (api.yaml; controller = tên module = entity).
// BaseCrudService CHO SẴN searchPaged · getById · create · edit · delete · batchDelete · exportRequest (R47) · importTemplate · importExcel — KHÔNG override.
// Module CHỈ thêm endpoint riêng mà màn THỰC SỰ gọi: Count (hàng chip) · SearchHotels · GetDefaultStatus · SearchGroups · FindDuplicates · CountReferences · CountReferencesBatch · BatchActivate · BatchDeactivate.
// THEO KHÁCH SẠN (H1, A-83): khách sạn GHI do máy chủ suy từ vai trò; tham số `hotelId` chỉ là khách sạn đang XEM (đọc chéo CHỈ-ĐỌC — R-03-02-2). Vai trò chưa gắn khách sạn ⇒ 400 HOTEL_NOT_ASSIGNED; Id khách sạn khác ⇒ 403.
// KHÔNG có lời gọi tra cứu mã số thuế (R-03-02-36).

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
  PartnerBatchReferenceCountDTO, PartnerCommand, PartnerDTO, PartnerDefaultStatus, PartnerDuplicate, PartnerGroupOption, PartnerHotelOption, PartnerReferenceCountDTO,
} from './partner.model';
import type { PartnerDuplicateQuery } from './partner.util';

@Injectable()
export class PartnerService extends BaseCrudService<PartnerDTO, PartnerCommand> {
  constructor(
    http: HttpClient,
    appClientSettings: AppClientSettings,
    appCommon: AppCommonService,
  ) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/Partner');
  }

  /** URL của ô chọn Nhóm nguồn khách (`ct-select-for-api` tự gọi `?key=` khi gõ tìm từ 2 ký tự). */
  get groupSearchUrl(): string {
    return `${this.url}/SearchGroups`;
  }

  /**
   * Đếm cho HÀNG CHIP trạng thái (GET /Count, quyền Index): «Tất cả» + Sử dụng + Không sử dụng. Tham số: bộ lọc Khách sạn / Mã / Tên / Điện thoại / Email / Địa chỉ đang áp (lớp nền đã bỏ cột chip `status` và phân trang).
   * Trả về: phong bì có `data` là mảng `{ status: 1 | 0 | null, count }`.
   */
  count(params: Record<string, unknown> = {}): Observable<ApiResponseData<StatusCountRow[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<StatusCountRow[]>>(this.url + '/Count', this.appCommon.getHeaders(params)));
  }

  /**
   * Danh sách khách sạn của ô lọc (GET /SearchHotels?key=, quyền Index; VW-07): mọi khách sạn đang Sử dụng + khách sạn của vai trò (`isCurrent`), tối đa 10 mục. Màn gọi MỘT lần lúc mở để biết khách sạn của vai trò
   * ⇒ quyết chế độ CHỈ ĐỌC. Tham số: `key` từ khoá Mã / Tên (trống = 10 mục đầu). Trả về: phong bì có `data` là mảng khách sạn.
   */
  searchHotels(key = ''): Observable<ApiResponseData<PartnerHotelOption[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<PartnerHotelOption[]>>(this.url + '/SearchHotels', this.appCommon.getHeaders({ key })));
  }

  /**
   * Khách sạn đang xem đã có đối tác mặc định chưa (GET /GetDefaultStatus?hotelId=, quyền Index; R-03-02-27). Tham số: `hotelId` khách sạn đang xem, null = không gửi (khách sạn của vai trò).
   * Trả về: phong bì có `data` là `{ hotelId, hasDefault }`.
   */
  getDefaultStatus(hotelId: number | null): Observable<ApiResponseData<PartnerDefaultStatus>> {
    const params = hotelId === null ? {} : { hotelId };
    return this.applyDefaultPipe(this.http.get<ApiResponseData<PartnerDefaultStatus>>(this.url + '/GetDefaultStatus', this.appCommon.getHeaders(params)));
  }

  /**
   * Nhóm nguồn khách đang Sử dụng của khách sạn của vai trò (GET /SearchGroups?key=, quyền Index; tối đa 10 mục). Tham số: `key` từ khoá Mã / Tên (trống = 10 mục đầu).
   * Trả về: phong bì có `data` là mảng `{ id, code, name, displayName }`.
   */
  searchGroups(key = ''): Observable<ApiResponseData<PartnerGroupOption[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<PartnerGroupOption[]>>(this.url + '/SearchGroups', this.appCommon.getHeaders({ key })));
  }

  /**
   * Danh sách đối tác trùng mềm (POST /FindDuplicates, quyền Index; R-03-02-8/10) — nội dung của hộp cảnh báo M4. Tham số: `query` Tên / MST / Điện thoại đang nhập, kèm `id` khi Sửa (máy chủ loại trừ chính nó và chỉ tìm khi một trong ba đổi).
   * Chỉ đọc (POST vì thân mang giá trị nhập) ⇒ pipe mặc định. Trả về: phong bì có `data` là mảng đối tác trùng, tối đa 100.
   */
  findDuplicates(query: PartnerDuplicateQuery): Observable<ApiResponseData<PartnerDuplicate[]>> {
    return this.applyDefaultPipe(this.http.post<ApiResponseData<PartnerDuplicate[]>>(`${this.url}/FindDuplicates`, query));
  }

  /**
   * Đếm bản ghi đang tham chiếu một đối tác theo từng bảng (GET /CountReferences/{id}, quyền Index): hộp Sửa gọi trước khi hiện hộp xác nhận xoá (R-03-02-20/21).
   * Tham số: `id` đối tác. Trả về: phong bì có `data` là mảng `{ tableName, count }` chỉ gồm bảng có count > 0.
   */
  countReferences(id: number): Observable<ApiResponseData<PartnerReferenceCountDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<PartnerReferenceCountDTO[]>>(`${this.url}/CountReferences/${id}`));
  }

  /**
   * Đếm tham chiếu theo TỪNG DÒNG đã chọn (POST /CountReferencesBatch, quyền Index, tối đa 100 Id): nuôi hộp đếm-trước của «Xoá hàng loạt» (recipe B24).
   * Tham số: `ids` Id các dòng đã chọn. Trả về: phong bì có `data` là mảng `{ id, code, name, count }` chỉ gồm dòng có count > 0.
   */
  countReferencesBatch(ids: number[]): Observable<ApiResponseData<PartnerBatchReferenceCountDTO[]>> {
    const body: BatchActionRequest<unknown> = { selectedIds: ids };
    return this.applyDefaultPipe(this.http.post<ApiResponseData<PartnerBatchReferenceCountDTO[]>>(`${this.url}/CountReferencesBatch`, body));
  }

  /**
   * Đặt Sử dụng hàng loạt (POST /BatchActivate, quyền Edit; R-03-02-35). Tham số: `ids` Id các dòng đã chọn; `note` ghi chú (tuỳ chọn). Trả về: phong bì có `data` là BulkResult (kết quả từng dòng).
   */
  batchActivate(ids: number[], note?: string): Observable<ApiResponseData<BulkResult>> {
    return this.batchAction('/BatchActivate', { selectedIds: ids, note });
  }

  /**
   * Đặt Ngừng sử dụng hàng loạt (POST /BatchDeactivate, quyền Edit; R-03-02-35): đối tác mặc định bị máy chủ loại (DEFAULT_PROTECTED — R-03-02-24). Tham số: `ids`; `note` (tuỳ chọn). Trả về: phong bì có `data` là BulkResult.
   */
  batchDeactivate(ids: number[], note?: string): Observable<ApiResponseData<BulkResult>> {
    return this.batchAction('/BatchDeactivate', { selectedIds: ids, note });
  }
}
