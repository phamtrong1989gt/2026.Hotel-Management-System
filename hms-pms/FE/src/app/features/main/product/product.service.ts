// product.service.ts — gen bởi fe-developer (extends BaseCrudService). baseUrl = serverAPI + feDomain.apiPrefix (/api/main) + '/Product' (api.yaml baseRoute api/main/Product; controller = tên module = entity).
// BaseCrudService CHO SẴN searchPaged · getById · create · edit · delete · batchDelete (R53) · exportRequest (R47) · importTemplate · importExcel — KHÔNG override.
// Module CHỈ thêm endpoint riêng của api.yaml mà màn THỰC SỰ gọi: Count (hàng chip trạng thái) · CountReferences (khoá đơn vị / ngừng sử dụng / xoá) · CountReferencesBatch · BatchActivate · BatchDeactivate
// · EditPricing (quyền riêng) · SearchServices (ô «Dịch vụ liên kết») · SearchUnits (đơn vị tính của khách sạn — A-97).
// THEO KHÁCH SẠN (H1, A-83): KHÔNG có tham số HotelId ở bất kỳ hàm nào — khách sạn do máy chủ suy từ vai trò đang dùng; vai trò chưa gắn khách sạn ⇒ 400 HOTEL_NOT_ASSIGNED (interceptor chung toast câu của máy chủ);
// Id khách sạn khác ⇒ 403 HOTEL_ACCESS_DENIED do `errorInterceptor` xử lý (fe-patterns §B26) — service KHÔNG có nhánh 403 riêng và KHÔNG gắn RAW_ERROR.

import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import { BatchActionRequest } from '@core/models/batch-action.model';
import { BulkResult } from '@core/models/bulk-result.model';
import type { StatusCountRow } from '@ui/status-chips';
import type { UnitOption } from '../../shared/unit-options.util';
import {
  EditProductPricingPayload, ProductBatchReferenceCountDTO, ProductCommand, ProductDTO, ProductReferenceCountDTO, ProductServiceOptionDTO,
} from './product.model';

@Injectable()
export class ProductService extends BaseCrudService<ProductDTO, ProductCommand> {
  constructor(
    http: HttpClient,
    appClientSettings: AppClientSettings,
    appCommon: AppCommonService,
  ) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/Product');
  }

  /**
   * Đếm cho HÀNG CHIP trạng thái (GET /Count, quyền Index): «Tất cả» + Sử dụng + Ngừng sử dụng. Tham số: bộ lọc Mã / Tên / Đơn vị đang áp (lớp nền đã bỏ cột chip `status` và phân trang).
   * Lệnh ĐỌC nên dùng pipe mặc định. Trả về: phong bì có `data` là mảng `{ status: 1 | 0 | null, count }` (BE StatusCountBuilder.BuildBool).
   */
  count(params: Record<string, unknown> = {}): Observable<ApiResponseData<StatusCountRow[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<StatusCountRow[]>>(this.url + '/Count', this.appCommon.getHeaders(params)));
  }

  /**
   * Đếm bản ghi đang tham chiếu một sản phẩm theo từng bảng (GET /CountReferences/{id}, quyền Index): khoá ô Đơn vị khi mở hộp Sửa, cảnh báo khi Ngừng sử dụng và chặn xoá (R-02-11-6 / 19 / 20).
   * Trả về: phong bì có `data` là mảng `{ tableName, count }` chỉ gồm bảng có số > 0; rỗng = không còn tham chiếu / Id không còn. Id khách sạn khác ⇒ 403. Chỉ đọc.
   */
  countReferences(id: number): Observable<ApiResponseData<ProductReferenceCountDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ProductReferenceCountDTO[]>>(`${this.url}/CountReferences/${id}`));
  }

  /**
   * Đếm tham chiếu theo TỪNG DÒNG đã chọn (POST /CountReferencesBatch, quyền Index, tối đa 100 Id): nuôi hộp xác nhận «Đặt Ngừng sử dụng hàng loạt» (recipe fe-patterns §B24).
   * Trả về: phong bì có `data` là mảng `{ id, code, name, count }` chỉ gồm dòng ĐANG Sử dụng có số > 0; có Id khách sạn khác ⇒ 403 cả lô. POST vì thân mang danh sách Id ⇒ pipe mặc định.
   */
  countReferencesBatch(ids: number[]): Observable<ApiResponseData<ProductBatchReferenceCountDTO[]>> {
    const body: BatchActionRequest<unknown> = { selectedIds: ids };
    return this.applyDefaultPipe(this.http.post<ApiResponseData<ProductBatchReferenceCountDTO[]>>(`${this.url}/CountReferencesBatch`, body));
  }

  /**
   * Đặt Sử dụng hàng loạt (POST /BatchActivate, quyền Edit): dòng đã Sử dụng được bỏ qua; dòng không có / có dịch vụ không hợp lệ ⇒ SERVICE_REQUIRED / SERVICE_INVALID ở bảng kết quả (R-02-11-27).
   * Trả về: phong bì có `data` là BulkResult để màn báo cáo qua BulkResultDialog khi có lỗi.
   */
  batchActivate(ids: number[], note?: string): Observable<ApiResponseData<BulkResult>> {
    return this.batchAction('/BatchActivate', { selectedIds: ids, note });
  }

  /**
   * Đặt Ngừng sử dụng hàng loạt (POST /BatchDeactivate, quyền Edit): dòng đã ngừng được bỏ qua. Máy chủ KHÔNG ép cờ xác nhận — bước đếm tham chiếu + hộp xác nhận là của giao diện (R-02-11-20).
   * Trả về: phong bì có `data` là BulkResult.
   */
  batchDeactivate(ids: number[], note?: string): Observable<ApiResponseData<BulkResult>> {
    return this.batchAction('/BatchDeactivate', { selectedIds: ids, note });
  }

  /**
   * Đổi Giá bán / Giá nhập / Theo dõi tồn kho (PUT /EditPricing, quyền riêng EditPricing — R-02-11-28). Lệnh GHI nên dùng pipe mutation (không thử lại).
   * Trả về: phong bì có `data` là ProductDTO mới; `needsOpeningStock` = true khi cờ kho đổi Không → Có (R-02-11-18).
   */
  editPricing(payload: EditProductPricingPayload): Observable<ApiResponseData<ProductDTO>> {
    return this.applyMutationPipe(this.http.put<ApiResponseData<ProductDTO>>(`${this.url}/EditPricing`, payload));
  }

  /**
   * Dịch vụ chọn được cho ô «Dịch vụ liên kết» (GET /SearchServices, quyền Index): BillType 1, đang Sử dụng, của khách sạn; tối đa 50 mục, Mã tăng dần; `key` lọc theo Mã / Tên (R-02-11-12).
   * Trả về: phong bì có `data` là mảng `ProductServiceOptionDTO`.
   */
  searchServices(key = ''): Observable<ApiResponseData<ProductServiceOptionDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ProductServiceOptionDTO[]>>(`${this.url}/SearchServices`, this.appCommon.getHeaders({ key })));
  }

  /** Đơn vị tính của khách sạn của vai trò (GET /SearchUnits, quyền Index; danh mục theo khách sạn — A-97): mọi đơn vị kể cả Ngừng sử dụng, Tên tăng dần — nuôi ô «Đơn vị tính» và ô lọc cột Đơn vị. Chỉ đọc. */
  searchUnits(): Observable<ApiResponseData<UnitOption[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<UnitOption[]>>(`${this.url}/SearchUnits`));
  }
}
