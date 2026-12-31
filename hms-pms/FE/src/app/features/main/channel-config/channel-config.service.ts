// channel-config.service.ts — gọi API `api/main/ChannelConfig` (api.yaml: Get · SetActive · bốn lệnh Lưu · TestConnection · FetchRoomTypes). Không lời gọi nào mang mã khách sạn của PMS (A-83).
// Đọc qua `applyDefaultPipe`; lệnh ghi qua `applyMutationPipe` (KHÔNG retry).

import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import type {
  ChannelConnectionDTO, ChannelRoomOptionDTO, SaveChannelConnectionPayload, SaveChannelDefaultsPayload, SaveChannelRoomMapPayload, SaveChannelSchedulePayload,
} from './channel-config.model';

@Injectable()
export class ChannelConfigService extends BaseCrudService<ChannelConnectionDTO, SaveChannelConnectionPayload> {
  constructor(
    http: HttpClient,
    appClientSettings: AppClientSettings,
    appCommon: AppCommonService,
  ) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/ChannelConfig');
  }

  /** GET Get — cả trang của khách sạn đang mở. */
  getConnection(): Observable<ApiResponseData<ChannelConnectionDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ChannelConnectionDTO>>(this.url + '/Get'));
  }

  /** POST SetActive — bật / tắt Hotel Link. */
  setActive(active: boolean): Observable<ApiResponseData<boolean>> { return this.command('SetActive', { active }); }
  /** POST SaveConnection — mã khách sạn, khoá, chế độ. */
  saveConnection(payload: SaveChannelConnectionPayload): Observable<ApiResponseData<boolean>> { return this.command('SaveConnection', payload); }
  /** POST SaveRoomMap — cả bảng ghép loại phòng. */
  saveRoomMap(payload: SaveChannelRoomMapPayload): Observable<ApiResponseData<boolean>> { return this.command('SaveRoomMap', payload); }
  /** POST SaveDefaults — nguồn đặt, đối tác, thanh toán mặc định. */
  saveDefaults(payload: SaveChannelDefaultsPayload): Observable<ApiResponseData<boolean>> { return this.command('SaveDefaults', payload); }
  /** POST SaveSchedule — lịch đồng bộ. */
  saveSchedule(payload: SaveChannelSchedulePayload): Observable<ApiResponseData<boolean>> { return this.command('SaveSchedule', payload); }
  /** POST TestConnection — thử kết nối bằng cấu hình đã lưu. */
  testConnection(): Observable<ApiResponseData<boolean>> { return this.command('TestConnection', {}); }

  /** POST FetchRoomTypes — lấy danh sách loại phòng từ Hotel Link. */
  fetchRoomTypes(): Observable<ApiResponseData<ChannelRoomOptionDTO[]>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ChannelRoomOptionDTO[]>>(this.url + '/FetchRoomTypes', {}));
  }

  /** Gửi một lệnh ghi (không tự gửi lại). */
  private command(action: string, body: object): Observable<ApiResponseData<boolean>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<boolean>>(`${this.url}/${action}`, body));
  }
}
