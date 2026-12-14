// ticket-price-for-hour.service.ts — API của màn «Giá theo giờ». baseUrl = serverAPI + '/api/main/TicketPriceForHour' (api.yaml baseRoute).
// Màn không có danh sách / hộp Thêm - Sửa - Xoá theo dòng nên KHÔNG dùng searchPaged · create · edit · delete của BaseCrudService (lớp nền giữ để dùng chung quyền / lịch sử).
// THEO KHÁCH SẠN (A-83): KHÔNG tham số HotelId ở bất kỳ hàm nào của bảng giá; 403 / 400 khách sạn do interceptor chung xử lý.

import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import type {
  DeleteTicketPriceForHourTableCommand, SaveTicketPriceForHourTableCommand, TicketPriceForHourBoardDTO, TicketPriceForHourTableDTO, TicketPriceHourSettingDTO,
} from './ticket-price-for-hour.model';
import type { HourSettingValue } from './ticket-price-for-hour.util';

@Injectable()
export class TicketPriceForHourService extends BaseCrudService<TicketPriceForHourTableDTO, SaveTicketPriceForHourTableCommand> {
  constructor(
    http: HttpClient,
    appClientSettings: AppClientSettings,
    appCommon: AppCommonService,
  ) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/TicketPriceForHour');
  }

  /** Mọi thứ của một nhóm đối tác (GET /GetBoard, quyền Index); `partnerGroupId` trống ⇒ máy chủ chọn nhóm đầu đang có giá. */
  getBoard(partnerGroupId: number | null): Observable<ApiResponseData<TicketPriceForHourBoardDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<TicketPriceForHourBoardDTO>>(
      this.url + '/GetBoard', this.appCommon.getHeaders(partnerGroupId ? { partnerGroupId } : {})));
  }

  /** Tạo hoặc sửa một bảng cùng mọi mốc (POST /SaveTable, quyền Edit; bỏ mốc đang có đòi thêm quyền Delete). */
  saveTable(command: SaveTicketPriceForHourTableCommand): Observable<ApiResponseData<TicketPriceForHourTableDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<TicketPriceForHourTableDTO>>(this.url + '/SaveTable', command));
  }

  /** Xoá một bảng cùng mọi mốc (POST /DeleteTable, quyền Delete). */
  deleteTable(command: DeleteTicketPriceForHourTableCommand): Observable<ApiResponseData<TicketPriceForHourTableDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<TicketPriceForHourTableDTO>>(this.url + '/DeleteTable', command));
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
}
