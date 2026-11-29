// einvoice-tax-rate-map.service.ts — gọi API `api/main/EInvoiceTaxRateMap` (api.yaml: GetOverview · CreateEInvoiceTaxRateMap · Edit · Delete/{id} · SeedDefault). Màn không phân trang, không Excel, không hàng loạt.
// Đọc qua `applyDefaultPipe`; lệnh GHI qua `applyMutationPipe` (KHÔNG retry — chống trùng thật là `requestId` ở máy chủ; DELETE mang `requestId` trên tham số).

import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import {
  CreateEInvoiceTaxRateMapPayload, EInvoiceTaxRateMapDTO, EInvoiceTaxRateMapOverviewDTO, EInvoiceTaxRateMapSaveResultDTO, EditEInvoiceTaxRateMapPayload,
} from './einvoice-tax-rate-map.model';

@Injectable()
export class EInvoiceTaxRateMapService extends BaseCrudService<EInvoiceTaxRateMapDTO, EditEInvoiceTaxRateMapPayload> {
  constructor(
    http: HttpClient,
    appClientSettings: AppClientSettings,
    appCommon: AppCommonService,
  ) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/EInvoiceTaxRateMap');
  }

  /** GET GetOverview — lưới ánh xạ, khung «chưa ánh xạ», cờ nút nạp mặc định. */
  overview(): Observable<ApiResponseData<EInvoiceTaxRateMapOverviewDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<EInvoiceTaxRateMapOverviewDTO>>(this.url + '/GetOverview'));
  }

  /** POST CreateEInvoiceTaxRateMap. */
  createMap(payload: CreateEInvoiceTaxRateMapPayload): Observable<ApiResponseData<EInvoiceTaxRateMapSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<EInvoiceTaxRateMapSaveResultDTO>>(this.url + '/CreateEInvoiceTaxRateMap', payload));
  }

  /** PUT Edit. Tên khác `edit` của lớp nền (kiểu kết quả riêng). */
  editMap(payload: EditEInvoiceTaxRateMapPayload): Observable<ApiResponseData<EInvoiceTaxRateMapSaveResultDTO>> {
    return this.applyMutationPipe(this.http.put<ApiResponseData<EInvoiceTaxRateMapSaveResultDTO>>(this.url + '/Edit', payload));
  }

  /** DELETE Delete/{id}?requestId=. */
  removeMap(id: number, requestId: string): Observable<ApiResponseData<EInvoiceTaxRateMapSaveResultDTO>> {
    const params = new HttpParams().set('requestId', requestId);
    return this.applyMutationPipe(this.http.delete<ApiResponseData<EInvoiceTaxRateMapSaveResultDTO>>(this.url + '/Delete/' + id, { params }));
  }

  /** POST SeedDefault — «Thêm ba mức phổ biến». */
  seedDefault(requestId: string): Observable<ApiResponseData<EInvoiceTaxRateMapSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<EInvoiceTaxRateMapSaveResultDTO>>(this.url + '/SeedDefault', { requestId }));
  }
}
