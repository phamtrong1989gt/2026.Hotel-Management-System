// reconciliation/stock-reconciliation.service.ts — extends BaseCrudService. baseUrl = serverAPI + feDomain.apiPrefix (/api/main) + '/StockReconciliation' (api.yaml extraControllers StockReconciliation, baseRoute api/main/StockReconciliation; A-200: tách từ Stock).
// BaseCrudService CHO SẴN searchPaged (GET SearchPaged = M5 «Đối soát kho» — dòng kho tự sinh, quyền Index). KHÔNG create / edit / delete / export / import (R-12-05-20).
// THEO KHÁCH SẠN (H1, A-83): KHÔNG có HotelId ở hàm nào — khách sạn do máy chủ suy từ vai trò. Mọi lệnh của controller StockReconciliation là lệnh ĐỌC (pipe mặc định).

import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import { StockReconciliationDTO } from '../stock.model';

@Injectable()
export class StockReconciliationService extends BaseCrudService<StockReconciliationDTO, never> {
  constructor(
    http: HttpClient,
    appClientSettings: AppClientSettings,
    appCommon: AppCommonService,
  ) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/StockReconciliation');
  }

  /** Danh sách nạp sẵn của ô lọc Sản phẩm / Người ghi ở M5 (GET /GetFilterOptions, quyền Index): mọi sản phẩm của khách sạn và người đã ghi sổ. */
  filterOptions(): Observable<ApiResponseData<unknown>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<unknown>>(this.url + '/GetFilterOptions'));
  }

  /** M6 — một dòng tự sinh kèm giao dịch nguồn (GET /GetById/{id}, quyền Detail). */
  reconciliationDetail(id: number): Observable<ApiResponseData<StockReconciliationDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<StockReconciliationDTO>>(`${this.url}/GetById/${id}`));
  }

  /** Ngày hệ thống + danh sách kho (GET /GetFormContext, quyền Index). */
  formContext(): Observable<ApiResponseData<unknown>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<unknown>>(this.url + '/GetFormContext'));
  }
}
