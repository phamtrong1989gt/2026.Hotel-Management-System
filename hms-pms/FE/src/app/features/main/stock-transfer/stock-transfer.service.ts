// stock-transfer.service.ts — extends BaseCrudService. baseUrl = serverAPI + feDomain.apiPrefix (/api/main) + '/StockTransfer' (api.yaml baseRoute api/main/StockTransfer).
// BaseCrudService CHO SẴN searchPaged (GET SearchPaged). KHÔNG create / edit / delete / export / import: phiếu chỉ ghi thêm bằng lệnh riêng (R-12-07-20).
// THEO KHÁCH SẠN (H1, A-83): KHÔNG có HotelId ở hàm nào — khách sạn do máy chủ suy từ vai trò.

import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import {
  CreateStockTransferPayload, StockTransferDTO, StockTransferDetailDTO, StockTransferFormContextDTO, StockTransferProductOptionDTO, StockTransferSaveResultDTO,
  StockTransferStockDTO, StockTransferMovementDTO, StockTransferFilterOptionsDTO,
} from './stock-transfer.model';

@Injectable()
export class StockTransferService extends BaseCrudService<StockTransferDTO, CreateStockTransferPayload> {
  constructor(
    http: HttpClient,
    appClientSettings: AppClientSettings,
    appCommon: AppCommonService,
  ) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/StockTransfer');
  }

  /** Đường dẫn ô chọn sản phẩm của hộp «Chuyển kho» (`ct-select-for-api` tự gắn `?key=`). */
  get productSearchUrl(): string {
    return this.url + '/SearchProducts';
  }

  /** Danh sách chọn BAN ĐẦU của ô sản phẩm (GET /SearchProducts không từ khoá, quyền Index): tối đa 20 sản phẩm theo Mã. */
  searchProducts(): Observable<ApiResponseData<StockTransferProductOptionDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<StockTransferProductOptionDTO[]>>(this.productSearchUrl));
  }

  /** Ngày hệ thống + danh sách kho (GET /GetFormContext, quyền Index). */
  formContext(): Observable<ApiResponseData<StockTransferFormContextDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<StockTransferFormContextDTO>>(this.url + '/GetFormContext'));
  }

  /** Sản phẩm (mọi tình trạng) và người đã tạo phiếu cho hai ô lọc nạp sẵn (GET /GetFilterOptions, quyền Index). */
  filterOptions(): Observable<ApiResponseData<StockTransferFilterOptionsDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<StockTransferFilterOptionsDTO>>(this.url + '/GetFilterOptions'));
  }

  /** Tồn của sản phẩm ở kho nguồn / kho đích (GET /GetStock, quyền Index). Tham số trống không gửi. */
  stock(productId: number, fromWarehouseId: number | null, toWarehouseId: number | null): Observable<ApiResponseData<StockTransferStockDTO>> {
    const params: Record<string, number> = { productId };
    if (fromWarehouseId !== null) params['fromWarehouseId'] = fromWarehouseId;
    if (toWarehouseId !== null) params['toWarehouseId'] = toWarehouseId;
    return this.applyDefaultPipe(this.http.get<ApiResponseData<StockTransferStockDTO>>(this.url + '/GetStock', this.appCommon.getHeaders(params)));
  }

  /** Một phiếu kèm đơn vị tính (GET /GetById/{id}, quyền Detail). */
  detail(id: number): Observable<ApiResponseData<StockTransferDetailDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<StockTransferDetailDTO>>(`${this.url}/GetById/${id}`));
  }

  /** Hai dòng sổ kho của một phiếu (GET /GetMovements/{id}, quyền Detail). */
  movements(id: number): Observable<ApiResponseData<StockTransferMovementDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<StockTransferMovementDTO[]>>(`${this.url}/GetMovements/${id}`));
  }

  /** Chuyển kho (POST /CreateStockTransfer, quyền Create; K58). KHÔNG retry (mutation pipe) — gửi lại an toàn nhờ `requestId`. */
  createTransfer(payload: CreateStockTransferPayload): Observable<ApiResponseData<StockTransferSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<StockTransferSaveResultDTO>>(this.url + '/CreateStockTransfer', payload));
  }
}
