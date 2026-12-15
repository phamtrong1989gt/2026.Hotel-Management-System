// movement/stock-movement.service.ts — extends BaseCrudService. baseUrl = serverAPI + feDomain.apiPrefix (/api/main) + '/StockMovement' (api.yaml extraControllers StockMovement, baseRoute api/main/StockMovement; A-200: tách từ Stock).
// BaseCrudService CHO SẴN searchPaged (GET SearchPaged = sổ biến động M2, quyền Index). KHÔNG create / edit / delete / export / import: sổ chỉ ghi thêm (R-12-02-1; decisions #3).
// THEO KHÁCH SẠN (H1, A-83): KHÔNG có HotelId ở hàm nào — khách sạn do máy chủ suy từ vai trò. Mọi lệnh của controller StockMovement là lệnh ĐỌC (pipe mặc định).

import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import { StockCountRow, StockMovementDTO, StockMovementDetailDTO } from '../stock.model';

@Injectable()
export class StockMovementService extends BaseCrudService<StockMovementDTO, never> {
  constructor(
    http: HttpClient,
    appClientSettings: AppClientSettings,
    appCommon: AppCommonService,
  ) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/StockMovement');
  }

  /** Hàng chip Nghiệp vụ của M2 (GET /Count, quyền Index): cùng bộ lọc sổ trừ OperationGroup. */
  count(params: Record<string, unknown> = {}): Observable<ApiResponseData<StockCountRow[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<StockCountRow[]>>(this.url + '/Count', this.appCommon.getHeaders(params)));
  }

  /** Danh sách nạp sẵn của ô lọc Sản phẩm / Người ghi ở M2 (GET /GetFilterOptions, quyền Index): mọi sản phẩm của khách sạn và người đã ghi sổ. */
  filterOptions(): Observable<ApiResponseData<unknown>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<unknown>>(this.url + '/GetFilterOptions'));
  }

  /** M3 — một dòng sổ kèm đơn vị tính (GET /GetById/{id}, quyền Detail). */
  movementDetail(id: number): Observable<ApiResponseData<StockMovementDetailDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<StockMovementDetailDTO>>(`${this.url}/GetById/${id}`));
  }

  /** Ngày hệ thống + danh sách kho (GET /GetFormContext, quyền Index). */
  formContext(): Observable<ApiResponseData<unknown>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<unknown>>(this.url + '/GetFormContext'));
  }
}
