// declaration-setting.service.ts — gọi API `api/main/DeclarationSetting` (api.yaml: GetSetting · GetGuestKindCounts · Edit). KHÔNG danh sách / xoá / Excel (A-100).
// Đọc qua `applyDefaultPipe`; lệnh GHI qua `applyMutationPipe` (KHÔNG retry — chống trùng thật là `requestId` ở máy chủ).

import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import {
  DeclarationSettingDTO, DeclarationSettingGuestKindCountsDTO, DeclarationSettingSaveResultDTO, EditDeclarationSettingPayload,
} from './declaration-setting.model';

@Injectable()
export class DeclarationSettingService extends BaseCrudService<DeclarationSettingDTO, EditDeclarationSettingPayload> {
  constructor(
    http: HttpClient,
    appClientSettings: AppClientSettings,
    appCommon: AppCommonService,
  ) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/DeclarationSetting');
  }

  /** GET GetSetting — cấu hình của khách sạn đang mở (chưa có hàng ⇒ mặc định). */
  getSetting(): Observable<ApiResponseData<DeclarationSettingDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<DeclarationSettingDTO>>(this.url + '/GetSetting'));
  }

  /** GET GetGuestKindCounts — ba số khách theo loại + quốc tịch nội tệ. */
  getGuestKindCounts(): Observable<ApiResponseData<DeclarationSettingGuestKindCountsDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<DeclarationSettingGuestKindCountsDTO>>(this.url + '/GetGuestKindCounts'));
  }

  /** PUT Edit — Lưu bảy tham số. Tên khác `edit` của lớp nền (một hàng mỗi khách sạn, mang `requestId`). */
  saveSetting(payload: EditDeclarationSettingPayload): Observable<ApiResponseData<DeclarationSettingSaveResultDTO>> {
    return this.applyMutationPipe(this.http.put<ApiResponseData<DeclarationSettingSaveResultDTO>>(this.url + '/Edit', payload));
  }
}
