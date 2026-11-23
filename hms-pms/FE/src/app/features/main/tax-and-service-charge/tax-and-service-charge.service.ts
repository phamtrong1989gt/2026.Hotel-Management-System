// tax-and-service-charge.service.ts — gen bởi fe-developer (extends BaseCrudService). baseUrl = serverAPI + feDomain.apiPrefix (/api/main) + '/TaxAndServiceCharge' (api.yaml baseRoute api/main/TaxAndServiceCharge; controller = tên module = entity).
// BaseCrudService CHO SẴN searchPaged · getById · create · edit · delete · batchDelete (R53) · exportRequest (R47) · importTemplate · importExcel — KHÔNG override.
// Module CHỈ thêm endpoint riêng của api.yaml mà màn THỰC SỰ gọi: Count (hàng chip trạng thái) · BatchActivate · BatchDeactivate. KHÔNG CountReferences / CountReferencesBatch: số tham chiếu luôn 0 (R-02-13-8).
// THEO KHÁCH SẠN (H1, A-83): KHÔNG có tham số HotelId ở bất kỳ hàm nào — khách sạn do máy chủ suy từ vai trò đang dùng; vai trò chưa gắn khách sạn ⇒ 400 HOTEL_NOT_ASSIGNED, Id khách sạn khác ⇒ 403 HOTEL_ACCESS_DENIED.

import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import { BulkResult } from '@core/models/bulk-result.model';
import type { StatusCountRow } from '@ui/status-chips';
import { TaxAndServiceChargeCommand, TaxAndServiceChargeDTO } from './tax-and-service-charge.model';

@Injectable()
export class TaxAndServiceChargeService extends BaseCrudService<TaxAndServiceChargeDTO, TaxAndServiceChargeCommand> {
  constructor(
    http: HttpClient,
    appClientSettings: AppClientSettings,
    appCommon: AppCommonService,
  ) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/TaxAndServiceCharge');
  }

  /** Số đếm cho hàng chip trạng thái (GET /Count, quyền Index): «Tất cả» + Sử dụng + Không sử dụng theo bộ lọc Loại hiện tại. Tham số: `params` bộ lọc đang áp (cột chip và phân trang bị máy chủ bỏ qua). */
  count(params: Record<string, unknown> = {}): Observable<ApiResponseData<StatusCountRow[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<StatusCountRow[]>>(this.url + '/Count', this.appCommon.getHeaders(params)));
  }

  /** Đặt Sử dụng hàng loạt (POST /BatchActivate, quyền Edit) — `Status = true` từng dòng, bỏ qua dòng đã Sử dụng. Tham số: `ids` Id đã chọn; `note` ghi chú (không dùng). */
  batchActivate(ids: number[], note?: string): Observable<ApiResponseData<BulkResult>> {
    return this.batchAction('/BatchActivate', { selectedIds: ids, note });
  }

  /** Đặt Ngừng sử dụng hàng loạt (POST /BatchDeactivate, quyền Edit) — dòng là mức mặc định của khách sạn bị máy chủ chặn DEFAULT_LEVEL_LOCKED (hiện ở bảng kết quả từng dòng). Tham số: `ids`; `note`. */
  batchDeactivate(ids: number[], note?: string): Observable<ApiResponseData<BulkResult>> {
    return this.batchAction('/BatchDeactivate', { selectedIds: ids, note });
  }
}
