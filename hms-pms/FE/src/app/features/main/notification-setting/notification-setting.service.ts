// notification-setting.service.ts — gọi API `api/main/NotificationSetting` (api.yaml: GetSetting · Edit). KHÔNG danh sách / xoá / Excel / nhà cung cấp (A-101).
// Đọc qua `applyDefaultPipe`; lệnh GHI qua `applyMutationPipe` (KHÔNG retry).

import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import { EditNotificationSettingPayload, NotificationSettingDTO, NotificationSettingSaveResultDTO } from './notification-setting.model';

@Injectable()
export class NotificationSettingService extends BaseCrudService<NotificationSettingDTO, EditNotificationSettingPayload> {
  constructor(
    http: HttpClient,
    appClientSettings: AppClientSettings,
    appCommon: AppCommonService,
  ) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/NotificationSetting');
  }

  /** GET GetSetting — tham số của khách sạn đang mở (chưa có hàng ⇒ mặc định). */
  getSetting(): Observable<ApiResponseData<NotificationSettingDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<NotificationSettingDTO>>(this.url + '/GetSetting'));
  }

  /** PUT Edit — Lưu chín tham số. Tên khác `edit` của lớp nền (một hàng mỗi khách sạn, trả mã kết quả + cảnh báo). */
  saveSetting(payload: EditNotificationSettingPayload): Observable<ApiResponseData<NotificationSettingSaveResultDTO>> {
    return this.applyMutationPipe(this.http.put<ApiResponseData<NotificationSettingSaveResultDTO>>(this.url + '/Edit', payload));
  }
}
