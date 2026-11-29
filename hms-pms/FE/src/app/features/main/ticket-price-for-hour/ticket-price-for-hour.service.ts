// ticket-price-for-hour.service.ts — gen bởi fe-developer (extends BaseCrudService). baseUrl = serverAPI + feDomain.apiPrefix (/api/main) + '/TicketPriceForHour' (api.yaml baseRoute).
// BaseCrudService CHO SẴN searchPaged · getById · create · edit · delete · batchDelete (R53) — KHÔNG override. KHÔNG Xuất / Nhập Excel (dev chốt 2026-11-27).
// Module CHỈ thêm endpoint riêng của api.yaml mà màn THỰC SỰ gọi: Count (hàng chip) · SearchActiveRoomTypes / SearchActivePartnerGroups (ô chọn của hộp Thêm; ô LỌC gọi SearchRoomTypes / SearchPartnerGroups qua g-cell-find)
// · BatchDeactivate · GetSetting / SaveSetting (tham số giá giờ) · năm action của con TicketPriceForHourItem (quy ước `item_{action}` trên service cha, R88).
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
  TicketPriceForHourCommand, TicketPriceForHourDTO, TicketPriceForHourItemDTO, TicketPriceForHourOptionDTO, TicketPriceHourSettingDTO,
} from './ticket-price-for-hour.model';
import type { HourSettingValue } from './ticket-price-for-hour.util';

@Injectable()
export class TicketPriceForHourService extends BaseCrudService<TicketPriceForHourDTO, TicketPriceForHourCommand> {
  constructor(
    http: HttpClient,
    appClientSettings: AppClientSettings,
    appCommon: AppCommonService,
  ) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/TicketPriceForHour');
  }

  /** Địa chỉ ô chọn Loại phòng của hộp Thêm (chỉ đang Sử dụng, R-04-02-2); ô chọn tự nối `?key=`. */
  get activeRoomTypeSearchUrl(): string { return `${this.url}/SearchActiveRoomTypes`; }

  /** Địa chỉ ô chọn Nhóm nguồn khách của hộp Thêm (chỉ đang Sử dụng, nhãn «chưa có giá giờ» — R-04-02-29). */
  get activePartnerGroupSearchUrl(): string { return `${this.url}/SearchActivePartnerGroups`; }

  /** Số đếm cho hàng chip Hoạt động (GET /Count, quyền Index) theo bộ lọc đang áp. */
  count(params: Record<string, unknown> = {}): Observable<ApiResponseData<StatusCountRow[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<StatusCountRow[]>>(this.url + '/Count', this.appCommon.getHeaders(params)));
  }

  /** Danh sách ban đầu của ô chọn Loại phòng (tối đa 20; `key` rỗng = đầu danh sách). */
  searchActiveRoomTypes(key = ''): Observable<ApiResponseData<TicketPriceForHourOptionDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<TicketPriceForHourOptionDTO[]>>(this.activeRoomTypeSearchUrl, this.appCommon.getHeaders({ key })));
  }

  /** Danh sách ban đầu của ô chọn Nhóm nguồn khách (tối đa 20). */
  searchActivePartnerGroups(key = ''): Observable<ApiResponseData<TicketPriceForHourOptionDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<TicketPriceForHourOptionDTO[]>>(this.activePartnerGroupSearchUrl, this.appCommon.getHeaders({ key })));
  }

  /** Ngừng hoạt động hàng loạt (POST /BatchDeactivate, quyền Edit; R-04-02-46): trả kết quả từng dòng. */
  batchDeactivate(ids: number[], note?: string): Observable<ApiResponseData<BulkResult>> {
    return this.batchAction('/BatchDeactivate', { selectedIds: ids, note });
  }

  // ── Tham số giá giờ (một dòng mỗi khách sạn) ──────────────────────────────

  /** Tham số đang dùng (GET /GetSetting, quyền Index); chưa có dòng ⇒ máy chủ trả mặc định. */
  getSetting(): Observable<ApiResponseData<TicketPriceHourSettingDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<TicketPriceHourSettingDTO>>(this.url + '/GetSetting'));
  }

  /** Lưu tham số (PUT /SaveSetting, quyền Edit); phản hồi kèm cảnh báo mềm. */
  saveSetting(command: HourSettingValue): Observable<ApiResponseData<TicketPriceHourSettingDTO>> {
    return this.applyMutationPipe(this.http.put<ApiResponseData<TicketPriceHourSettingDTO>>(this.url + '/SaveSetting', command));
  }

  // ── CON: mốc giờ (TicketPriceForHourItem) ─────────────────────────────────

  /** Một trang mốc của MỘT tiêu đề (GET .../TicketPriceForHourItem/SearchPaged, quyền Index). */
  item_searchPaged(headerId: number, params: Record<string, unknown> = {}): Observable<ApiResponseData<TicketPriceForHourItemDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<TicketPriceForHourItemDTO[]>>(
      `${this.url}/TicketPriceForHourItem/SearchPaged`, this.appCommon.getHeaders({ ...params, ticketPriceForHourId: headerId })));
  }

  /** Một mốc mới nhất theo Id (hộp Sửa mốc nạp lại trước khi sửa). */
  item_getById(id: number): Observable<ApiResponseData<TicketPriceForHourItemDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<TicketPriceForHourItemDTO>>(`${this.url}/TicketPriceForHourItem/GetById/${id}`));
  }

  /** Thêm mốc (quyền Edit). */
  item_create(command: Record<string, number | null>): Observable<ApiResponseData<TicketPriceForHourItemDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<TicketPriceForHourItemDTO>>(`${this.url}/TicketPriceForHourItem/Create`, command));
  }

  /** Sửa mốc (quyền Edit). */
  item_edit(command: Record<string, number | null>): Observable<ApiResponseData<TicketPriceForHourItemDTO>> {
    return this.applyMutationPipe(this.http.put<ApiResponseData<TicketPriceForHourItemDTO>>(`${this.url}/TicketPriceForHourItem/Edit`, command));
  }

  /** Xoá thật một mốc (quyền Delete). */
  item_delete(id: number): Observable<ApiResponseData<TicketPriceForHourItemDTO>> {
    return this.applyMutationPipe(this.http.delete<ApiResponseData<TicketPriceForHourItemDTO>>(`${this.url}/TicketPriceForHourItem/Delete/${id}`));
  }
}
