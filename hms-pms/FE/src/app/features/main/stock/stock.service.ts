// stock.service.ts — extends BaseCrudService. baseUrl = serverAPI + feDomain.apiPrefix (/api/main) + '/Stock' (api.yaml baseRoute api/main/Stock). Nhập kho KHÔNG còn ở đây: màn «Phiếu nhập kho» có service riêng (features/main/stock-receipt, controller StockReceipt).
// BaseCrudService CHO SẴN searchPaged (GET SearchPaged = sổ biến động M2). KHÔNG create / edit / delete / export / import: sổ chỉ ghi thêm (R-12-02-1, R-12-05-20; decisions #3).
// THEO KHÁCH SẠN (H1, A-83): KHÔNG có HotelId ở hàm nào — khách sạn do máy chủ suy từ vai trò. Mọi lệnh của controller Stock là lệnh ĐỌC (pipe mặc định).

import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import {
  StockIntegrityIssueDTO, StockInventoryDTO, StockMovementDTO, StockMovementDetailDTO, StockProductOptionDTO, StockReconciliationDTO,
} from './stock.model';

/** Một ô đếm chip (`StatusCountDTO<E>` của lõi: «Tất cả» đầu). */
export interface StockCountRow { status: number | null; count: number; }

@Injectable()
export class StockService extends BaseCrudService<StockMovementDTO, never> {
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

  /** Hàng chip Nghiệp vụ của M2 (GET /Count, quyền Index): cùng bộ lọc sổ trừ OperationGroup. */
  count(params: Record<string, unknown> = {}): Observable<ApiResponseData<StockCountRow[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<StockCountRow[]>>(this.url + '/Count', this.appCommon.getHeaders(params)));
  }

  /** Danh sách nạp sẵn của ô lọc Sản phẩm / Người ghi ở M2, M5 (GET /GetFilterOptions, quyền Index): mọi sản phẩm của khách sạn và người đã ghi sổ. */
  filterOptions(): Observable<ApiResponseData<unknown>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<unknown>>(this.url + '/GetFilterOptions'));
  }

  /** M3 — một dòng sổ kèm đơn vị tính (GET /GetById/{id}, quyền Detail). */
  movementDetail(id: number): Observable<ApiResponseData<StockMovementDetailDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<StockMovementDetailDTO>>(`${this.url}/GetById/${id}`));
  }

  /** Đường dẫn ô chọn sản phẩm (`ct-select-for-api` tự gắn `?key=`): chỉ sản phẩm theo dõi kho + đang dùng. */
  get productSearchUrl(): string {
    return this.url + '/SearchProducts';
  }

  /** Danh sách chọn BAN ĐẦU của ô sản phẩm (GET /SearchProducts không từ khoá, quyền Index): tối đa 20 sản phẩm theo Mã. */
  searchProducts(): Observable<ApiResponseData<StockProductOptionDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<StockProductOptionDTO[]>>(this.productSearchUrl));
  }

  /** Ngày hệ thống + danh sách kho (GET /GetFormContext, quyền Index). */
  formContext(): Observable<ApiResponseData<unknown>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<unknown>>(this.url + '/GetFormContext'));
  }

  /** M5 — đối soát dòng kho tự sinh (GET /SearchReconciliation, quyền Index). */
  searchReconciliation(params: Record<string, unknown>): Observable<ApiResponseData<StockReconciliationDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<StockReconciliationDTO[]>>(this.url + '/SearchReconciliation', this.appCommon.getHeaders(params)));
  }

  /** M6 — một dòng tự sinh kèm giao dịch nguồn (GET /GetReconciliationById/{id}, quyền Detail). */
  reconciliationDetail(id: number): Observable<ApiResponseData<StockReconciliationDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<StockReconciliationDTO>>(`${this.url}/GetReconciliationById/${id}`));
  }

  /** M7 — kiểm toàn vẹn kho (GET /SearchIntegrity, quyền Index): Date · CheckCode + phân trang. M8 dùng dòng đã tải (không endpoint riêng). */
  searchIntegrity(params: Record<string, unknown>): Observable<ApiResponseData<StockIntegrityIssueDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<StockIntegrityIssueDTO[]>>(this.url + '/SearchIntegrity', this.appCommon.getHeaders(params)));
  }
}
