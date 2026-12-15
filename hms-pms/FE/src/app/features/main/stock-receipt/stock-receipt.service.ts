// stock-receipt.service.ts — extends BaseCrudService. baseUrl = serverAPI + feDomain.apiPrefix (/api/main) + '/StockReceipt' (api.yaml baseRoute api/main/StockReceipt).
// BaseCrudService CHO SẴN searchPaged (GET SearchPaged). KHÔNG edit / delete / export / import: phiếu chỉ ghi thêm bằng lệnh riêng; sai thì «Huỷ phiếu» (Cancel) rồi lập phiếu mới.
// THEO KHÁCH SẠN (H1, A-83): KHÔNG có HotelId ở hàm nào — khách sạn do máy chủ suy từ vai trò.

import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, map } from 'rxjs';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import {
  CancelStockReceiptPayload, CreateStockReceiptPayload, StockReceiptCountDTO, StockReceiptCountRow, StockReceiptDTO, StockReceiptDetailDTO, StockReceiptFilterOptionsDTO,
  StockReceiptFormContextDTO, StockReceiptSaveResultDTO,
} from './stock-receipt.model';
import { countRowsOf } from './stock-receipt.util';

@Injectable()
export class StockReceiptService extends BaseCrudService<StockReceiptDTO, CreateStockReceiptPayload> {
  constructor(
    http: HttpClient,
    appClientSettings: AppClientSettings,
    appCommon: AppCommonService,
  ) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/StockReceipt');
  }

  /**
   * Số đếm cho hàng chip (GET /Count, quyền Index): cùng bộ lọc của lưới trừ trạng thái. Máy chủ trả `{ all, posted, cancelled }`;
   * hàng chip của lõi đọc danh sách `[{ status, count }]` nên đổi lại ở đây (`all` = tổng hai nhóm).
   */
  count(params: Record<string, unknown> = {}): Observable<ApiResponseData<StockReceiptCountRow[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<StockReceiptCountDTO>>(this.url + '/Count', this.appCommon.getHeaders(params))).pipe(
      map((res) => ({ ...res, data: countRowsOf(res?.data) }) as ApiResponseData<StockReceiptCountRow[]>),
    );
  }

  /** Kho, sản phẩm và người lập phiếu cho ba ô lọc nạp sẵn (GET /GetFilterOptions, quyền Index). */
  filterOptions(): Observable<ApiResponseData<StockReceiptFilterOptionsDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<StockReceiptFilterOptionsDTO>>(this.url + '/GetFilterOptions'));
  }

  /** Ngày hệ thống + kho đang sử dụng + sản phẩm kèm tồn từng kho — MỘT lần cho cả hộp lập phiếu (GET /GetFormContext, quyền Index). */
  formContext(): Observable<ApiResponseData<StockReceiptFormContextDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<StockReceiptFormContextDTO>>(this.url + '/GetFormContext'));
  }

  /** Một phiếu kèm các dòng (GET /GetById/{id}, quyền Detail). */
  detail(id: number): Observable<ApiResponseData<StockReceiptDetailDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<StockReceiptDetailDTO>>(`${this.url}/GetById/${id}`));
  }

  /** Lập phiếu nhập (POST /Create, quyền Create). KHÔNG retry (mutation pipe) — gửi lại an toàn nhờ `requestId`. */
  createReceipt(payload: CreateStockReceiptPayload): Observable<ApiResponseData<StockReceiptSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<StockReceiptSaveResultDTO>>(this.url + '/Create', payload));
  }

  /** Huỷ phiếu nhập (POST /Cancel, quyền Cancel). KHÔNG retry (mutation pipe) — gửi lại an toàn nhờ `requestId`. */
  cancelReceipt(payload: CancelStockReceiptPayload): Observable<ApiResponseData<StockReceiptSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<StockReceiptSaveResultDTO>>(this.url + '/Cancel', payload));
  }
}
