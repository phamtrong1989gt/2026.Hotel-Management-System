// einvoice-provider.service.ts — gọi API `api/main/EInvoiceProvider` (api.yaml: GetOverview · SearchPaged · GetById · GetAdapters · GetSetting · CreateEInvoiceProvider · Edit · EditSetting).
// KHÔNG xoá / Excel / hàng loạt / Kiểm tra kết nối. Đọc qua `applyDefaultPipe`; lệnh GHI qua `applyMutationPipe` (KHÔNG retry — chống trùng thật là `requestId` ở máy chủ).
// [Bảo mật] Thân lệnh mang khoá chỉ đi trong body của POST / PUT (không URL, không tham số), lớp mã hoá của lõi giữ nguyên `null` và `""`.

import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import {
  CreateEInvoiceProviderPayload, EInvoiceProviderAdapterDTO, EInvoiceProviderConfigDTO, EInvoiceProviderConfigDetailDTO, EInvoiceProviderOverviewDTO,
  EInvoiceProviderSaveResultDTO, EInvoiceSettingDTO, EInvoiceSettingSaveResultDTO, EditEInvoiceProviderPayload, EditEInvoiceSettingPayload,
} from './einvoice-provider.model';

@Injectable()
export class EInvoiceProviderService extends BaseCrudService<EInvoiceProviderConfigDTO, EditEInvoiceProviderPayload> {
  constructor(
    http: HttpClient,
    appClientSettings: AppClientSettings,
    appCommon: AppCommonService,
  ) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/EInvoiceProvider');
  }

  /** GET GetOverview — đầu trang. */
  overview(): Observable<ApiResponseData<EInvoiceProviderOverviewDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<EInvoiceProviderOverviewDTO>>(this.url + '/GetOverview'));
  }

  /** GET GetById/{id} — chi tiết cho hộp sửa (không mang khoá). */
  detail(id: number): Observable<ApiResponseData<EInvoiceProviderConfigDetailDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<EInvoiceProviderConfigDetailDTO>>(this.url + '/GetById/' + id));
  }

  /** GET GetAdapters — ba bộ chuyển đổi và bảng khả năng. */
  adapters(): Observable<ApiResponseData<EInvoiceProviderAdapterDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<EInvoiceProviderAdapterDTO[]>>(this.url + '/GetAdapters'));
  }

  /** GET GetSetting — thiết lập hiện hành hoặc mặc định. */
  setting(): Observable<ApiResponseData<EInvoiceSettingDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<EInvoiceSettingDTO>>(this.url + '/GetSetting'));
  }

  /** POST CreateEInvoiceProvider. */
  createConfig(payload: CreateEInvoiceProviderPayload): Observable<ApiResponseData<EInvoiceProviderSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<EInvoiceProviderSaveResultDTO>>(this.url + '/CreateEInvoiceProvider', payload));
  }

  /** PUT Edit. Tên khác `edit` của lớp nền (kiểu kết quả riêng). */
  editConfig(payload: EditEInvoiceProviderPayload): Observable<ApiResponseData<EInvoiceProviderSaveResultDTO>> {
    return this.applyMutationPipe(this.http.put<ApiResponseData<EInvoiceProviderSaveResultDTO>>(this.url + '/Edit', payload));
  }

  /** PUT EditSetting — lưu thiết lập. */
  saveSetting(payload: EditEInvoiceSettingPayload): Observable<ApiResponseData<EInvoiceSettingSaveResultDTO>> {
    return this.applyMutationPipe(this.http.put<ApiResponseData<EInvoiceSettingSaveResultDTO>>(this.url + '/EditSetting', payload));
  }
}
