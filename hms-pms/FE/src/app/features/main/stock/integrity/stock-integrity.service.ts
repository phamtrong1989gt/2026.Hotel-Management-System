// integrity/stock-integrity.service.ts — extends BaseCrudService. baseUrl = serverAPI + feDomain.apiPrefix (/api/main) + '/StockIntegrity' (api.yaml extraControllers StockIntegrity, baseRoute api/main/StockIntegrity; A-200: tách từ Stock).
// BaseCrudService CHO SẴN searchPaged (GET SearchPaged = M7 «Kiểm toàn vẹn kho»: Date · CheckCode + phân trang, quyền Index). M8 dùng dòng đã tải (không endpoint riêng). KHÔNG create / edit / delete / export / import.
// THEO KHÁCH SẠN (H1, A-83): KHÔNG có HotelId ở hàm nào — khách sạn do máy chủ suy từ vai trò. Mọi lệnh của controller StockIntegrity là lệnh ĐỌC (pipe mặc định).

import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import { StockIntegrityIssueDTO } from '../stock.model';

@Injectable()
export class StockIntegrityService extends BaseCrudService<StockIntegrityIssueDTO, never> {
  constructor(
    http: HttpClient,
    appClientSettings: AppClientSettings,
    appCommon: AppCommonService,
  ) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/StockIntegrity');
  }

  /** Ngày hệ thống + danh sách kho (GET /GetFormContext, quyền Index): ngày kiểm mặc định = ngày hệ thống. */
  formContext(): Observable<ApiResponseData<unknown>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<unknown>>(this.url + '/GetFormContext'));
  }
}
