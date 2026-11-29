// ticket-price-early-late.service.ts — gen bởi fe-developer (extends BaseCrudService). baseUrl = serverAPI + feDomain.apiPrefix (/api/main) + '/TicketPriceEarlyLate' (api.yaml baseRoute).
// BaseCrudService CHO SẴN searchPaged · getById · create · edit · delete · batchDelete (R53) — KHÔNG override. KHÔNG Xuất / Nhập Excel (dev chốt 2026-11-27).
// Module CHỈ thêm endpoint riêng của api.yaml mà màn THỰC SỰ gọi: Count (hàng chip) · SearchActiveRoomTypes / SearchActivePartnerGroups (ô chọn của hộp Thêm; ô LỌC gọi SearchRoomTypes / SearchPartnerGroups qua g-cell-find)
// · BatchDeactivate · năm action của con TicketPriceEALCheckInItem (quy ước `item_{action}` trên service cha, R88).
// THEO KHÁCH SẠN (H1, A-83): KHÔNG tham số HotelId ở bất kỳ hàm nào; 403 / 400 khách sạn do interceptor chung xử lý.

import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import { BulkResult } from '@core/models/bulk-result.model';
import type { StatusCountRow } from '@ui/status-chips';
import {
  TicketPriceEALCheckInCommand, TicketPriceEALCheckInDTO, TicketPriceEALCheckInItemDTO, TicketPriceEALOptionDTO,
} from './ticket-price-early-late.model';

@Injectable()
export class TicketPriceEarlyLateService extends BaseCrudService<TicketPriceEALCheckInDTO, TicketPriceEALCheckInCommand> {
  constructor(
    http: HttpClient,
    appClientSettings: AppClientSettings,
    appCommon: AppCommonService,
  ) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/TicketPriceEarlyLate');
  }

  /** Địa chỉ ô chọn Loại phòng của hộp Thêm (chỉ đang Sử dụng, R-04-03-2); ô chọn tự nối `?key=`. */
  get activeRoomTypeSearchUrl(): string { return `${this.url}/SearchActiveRoomTypes`; }

  /** Địa chỉ ô chọn Nhóm nguồn khách của hộp Thêm (chỉ đang Sử dụng, nhãn «chưa có phụ phí» — R-04-03-30). */
  get activePartnerGroupSearchUrl(): string { return `${this.url}/SearchActivePartnerGroups`; }

  /** Số đếm cho hàng chip Hoạt động (GET /Count, quyền Index) theo bộ lọc đang áp. */
  count(params: Record<string, unknown> = {}): Observable<ApiResponseData<StatusCountRow[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<StatusCountRow[]>>(this.url + '/Count', this.appCommon.getHeaders(params)));
  }

  /** Danh sách ban đầu của ô chọn Loại phòng (tối đa 20; `key` rỗng = đầu danh sách). */
  searchActiveRoomTypes(key = ''): Observable<ApiResponseData<TicketPriceEALOptionDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<TicketPriceEALOptionDTO[]>>(this.activeRoomTypeSearchUrl, this.appCommon.getHeaders({ key })));
  }

  /** Danh sách ban đầu của ô chọn Nhóm nguồn khách (tối đa 20). */
  searchActivePartnerGroups(key = ''): Observable<ApiResponseData<TicketPriceEALOptionDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<TicketPriceEALOptionDTO[]>>(this.activePartnerGroupSearchUrl, this.appCommon.getHeaders({ key })));
  }

  /** Ngừng hoạt động hàng loạt (POST /BatchDeactivate, quyền Edit; R-04-03-45): trả kết quả từng dòng. */
  batchDeactivate(ids: number[], note?: string): Observable<ApiResponseData<BulkResult>> {
    return this.batchAction('/BatchDeactivate', { selectedIds: ids, note });
  }

  // ── CON: mốc giờ lệch (TicketPriceEALCheckInItem) ─────────────────────────

  /** Một trang mốc của MỘT tiêu đề, MỘT loại (GET .../TicketPriceEALCheckInItem/SearchPaged, quyền Index). */
  item_searchPaged(headerId: number, type: number, params: Record<string, unknown> = {}): Observable<ApiResponseData<TicketPriceEALCheckInItemDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<TicketPriceEALCheckInItemDTO[]>>(
      `${this.url}/TicketPriceEALCheckInItem/SearchPaged`, this.appCommon.getHeaders({ ...params, ticketPriceEALCheckInId: headerId, type })));
  }

  /** Một mốc mới nhất theo Id (hộp Sửa mốc nạp lại trước khi sửa). */
  item_getById(id: number): Observable<ApiResponseData<TicketPriceEALCheckInItemDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<TicketPriceEALCheckInItemDTO>>(`${this.url}/TicketPriceEALCheckInItem/GetById/${id}`));
  }

  /** Thêm mốc (quyền Edit). */
  item_create(command: Record<string, number | null>): Observable<ApiResponseData<TicketPriceEALCheckInItemDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<TicketPriceEALCheckInItemDTO>>(`${this.url}/TicketPriceEALCheckInItem/Create`, command));
  }

  /** Sửa mốc (quyền Edit). */
  item_edit(command: Record<string, number | null>): Observable<ApiResponseData<TicketPriceEALCheckInItemDTO>> {
    return this.applyMutationPipe(this.http.put<ApiResponseData<TicketPriceEALCheckInItemDTO>>(`${this.url}/TicketPriceEALCheckInItem/Edit`, command));
  }

  /** Xoá thật một mốc (quyền Delete). */
  item_delete(id: number): Observable<ApiResponseData<TicketPriceEALCheckInItemDTO>> {
    return this.applyMutationPipe(this.http.delete<ApiResponseData<TicketPriceEALCheckInItemDTO>>(`${this.url}/TicketPriceEALCheckInItem/Delete/${id}`));
  }
}
