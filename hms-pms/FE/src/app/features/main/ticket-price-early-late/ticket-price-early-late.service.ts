// ticket-price-early-late.service.ts — API của màn «Phụ phí đến sớm và về muộn». baseUrl = serverAPI + '/api/main/TicketPriceEarlyLate' (api.yaml baseRoute).
// Màn không có danh sách / hộp Thêm - Sửa - Xoá theo dòng nên KHÔNG dùng searchPaged · create · edit · delete của BaseCrudService (lớp nền giữ để dùng chung quyền / lịch sử).
// THEO KHÁCH SẠN (A-83): KHÔNG tham số HotelId ở bất kỳ hàm nào; 403 / 400 khách sạn do interceptor chung xử lý.

import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import type {
  DeleteTicketPriceEALTableCommand, SaveTicketPriceEALTableCommand, TicketPriceEALBoardDTO, TicketPriceEALTableDTO,
} from './ticket-price-early-late.model';

@Injectable()
export class TicketPriceEarlyLateService extends BaseCrudService<TicketPriceEALTableDTO, SaveTicketPriceEALTableCommand> {
  constructor(
    http: HttpClient,
    appClientSettings: AppClientSettings,
    appCommon: AppCommonService,
  ) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/TicketPriceEarlyLate');
  }

  /** Mọi thứ của một nhóm đối tác (GET /GetBoard, quyền Index); `partnerGroupId` trống ⇒ máy chủ chọn nhóm đầu đang có phụ phí. */
  getBoard(partnerGroupId: number | null): Observable<ApiResponseData<TicketPriceEALBoardDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<TicketPriceEALBoardDTO>>(
      this.url + '/GetBoard', this.appCommon.getHeaders(partnerGroupId ? { partnerGroupId } : {})));
  }

  /** Tạo hoặc sửa một bảng cùng mọi mốc (POST /SaveTable, quyền Edit; bỏ mốc đang có đòi thêm quyền Delete). */
  saveTable(command: SaveTicketPriceEALTableCommand): Observable<ApiResponseData<TicketPriceEALTableDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<TicketPriceEALTableDTO>>(this.url + '/SaveTable', command));
  }

  /** Xoá một bảng cùng mọi mốc (POST /DeleteTable, quyền Delete). */
  deleteTable(command: DeleteTicketPriceEALTableCommand): Observable<ApiResponseData<TicketPriceEALTableDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<TicketPriceEALTableDTO>>(this.url + '/DeleteTable', command));
  }
}
