// stock.service.ts — extends BaseCrudService. baseUrl = serverAPI + feDomain.apiPrefix (/api/main) + '/Stock' (api.yaml baseRoute api/main/Stock) — CHỈ M1 «Tồn kho» (SearchInventory · CountInventory · GetFormContext).
// A-200 (dev 2026-12-15): controller Stock đã TÁCH — sổ biến động có StockMovementService (movement/), đối soát kho có StockReconciliationService (reconciliation/), kiểm toàn vẹn có StockIntegrityService (integrity/); nhập kho: màn StockReceipt riêng.
// KHÔNG searchPaged ở controller này (M1 đọc SearchInventory) · KHÔNG create / edit / delete / export / import: sổ chỉ ghi thêm (R-12-02-1, R-12-05-20; decisions #3).
// THEO KHÁCH SẠN (H1, A-83): KHÔNG có HotelId ở hàm nào — khách sạn do máy chủ suy từ vai trò. Mọi lệnh của controller Stock là lệnh ĐỌC (pipe mặc định).

import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import { StockCountRow, StockInventoryDTO } from './stock.model';

@Injectable()
export class StockService extends BaseCrudService<StockInventoryDTO, never> {
  constructor(
    http: HttpClient,
    appClientSettings: AppClientSettings,
    appCommon: AppCommonService,
  ) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/Stock');
  }

  /** M1 — danh sách tồn (GET /SearchInventory, quyền Index). Tham số: AsOfDate · WarehouseId (nối phẩy) · ByWarehouse · Level (nối phẩy) · Key + phân trang / sắp. */
  searchInventory(params: Record<string, unknown>): Observable<ApiResponseData<StockInventoryDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<StockInventoryDTO[]>>(this.url + '/SearchInventory', this.appCommon.getHeaders(params)));
  }

  /** Hàng chip Tình trạng của M1 (GET /CountInventory, quyền Index): cùng tham số trừ Level (lớp nền đã bỏ cột chip + phân trang). */
  countInventory(params: Record<string, unknown> = {}): Observable<ApiResponseData<StockCountRow[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<StockCountRow[]>>(this.url + '/CountInventory', this.appCommon.getHeaders(params)));
  }

  /** Ngày hệ thống + danh sách kho (GET /GetFormContext, quyền Index). */
  formContext(): Observable<ApiResponseData<unknown>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<unknown>>(this.url + '/GetFormContext'));
  }
}
