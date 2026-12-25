// service.service.ts — gen bởi fe-developer (extends BaseCrudService). baseUrl = serverAPI + feDomain.apiPrefix (/api/main) + '/Service' (api.yaml baseRoute api/main/Service; controller = tên module = entity).
// BaseCrudService CHO SẴN searchPaged · getById · create · edit · delete · batchDelete (R53) · exportRequest (R47) · importTemplate · importExcel — KHÔNG override.
// Module CHỈ thêm endpoint riêng của api.yaml mà màn THỰC SỰ gọi: Count (hàng chip trạng thái) · CountReferences (xoá / ngừng sử dụng) · CountReferencesBatch · BatchActivate · BatchDeactivate · BatchSetTaxRate · BatchSetServiceCharge
// · ChangePricing · SearchServiceTypes · SearchWarehouses · SearchTaxLevels · SearchChargeLevels · GetCreateDefaults.
// THEO KHÁCH SẠN (H1, A-83): KHÔNG có tham số HotelId ở bất kỳ hàm nào — khách sạn do máy chủ suy từ vai trò đang dùng; vai trò chưa gắn khách sạn ⇒ 400 HOTEL_NOT_ASSIGNED (interceptor chung toast câu của máy chủ);
// Id khách sạn khác ⇒ 403 HOTEL_ACCESS_DENIED do `errorInterceptor` xử lý (token INLINE_FORBIDDEN_CODES mặc định, fe-patterns §B26) — service KHÔNG có nhánh 403 riêng và KHÔNG gắn RAW_ERROR.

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
  ChangePricingPayload, ServiceBatchRateRequest, ServiceBatchReferenceCountDTO, ServiceCommand, ServiceCreateDefaultsDTO, ServiceDTO, ServiceRateLevelDTO,
  ServiceReferenceCountDTO, ServiceTypeOptionDTO, ServiceWarehouseOptionDTO,
} from './service.model';

@Injectable()
export class ServiceService extends BaseCrudService<ServiceDTO, ServiceCommand> {
  constructor(
    http: HttpClient,
    appClientSettings: AppClientSettings,
    appCommon: AppCommonService,
  ) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/Service');
  }

  /**
   * Địa chỉ gốc để `ct-select-for-api` của hộp THÊM tự gọi tìm loại dịch vụ (GET; Angular nối thêm `&key=…` vì URL đã có `?`): CHỈ loại đang Sử dụng (`activeOnly=true`, R-02-10-5/6). Ô LỌC ở tiêu đề cột dùng `SERVICE_TYPE_FILTER_API` (mọi loại).
   * Trả về: URL tuyệt đối kèm `activeOnly=true`.
   */
  get activeServiceTypeSearchUrl(): string {
    return `${this.url}/SearchServiceTypes?activeOnly=true`;
  }

  /** Địa chỉ gốc để `ct-select-for-api` của ô «Kho xuất khi bán» tự gọi tìm kho (GET, `?key=…`): kho đang Sử dụng của khách sạn (api.yaml SearchWarehouses). Trả về: URL tuyệt đối. */
  get warehouseSearchUrl(): string {
    return `${this.url}/SearchWarehouses`;
  }

  /**
   * Đếm cho HÀNG CHIP trạng thái (GET /Count, quyền Index): «Tất cả» + Sử dụng + Không sử dụng. Tham số: bộ lọc Loại / Mã / Tên / Đơn vị đang áp (lớp nền đã bỏ cột chip `status` và phân trang).
   * Lệnh ĐỌC nên dùng pipe mặc định (gọi lại an toàn). Trả về: phong bì có `data` là mảng `{ status: 1 | 0 | null, count }` (BE StatusCountBuilder.BuildBool).
   */
  count(params: Record<string, unknown> = {}): Observable<ApiResponseData<StatusCountRow[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<StatusCountRow[]>>(this.url + '/Count', this.appCommon.getHeaders(params)));
  }

  /**
   * Đếm bản ghi đang tham chiếu một dịch vụ theo từng bảng (GET /CountReferences/{id}, quyền Index): gọi trước khi hiện hộp xác nhận xoá và khi Lưu mà Trạng thái bật → tắt (R-02-10-35/37).
   * Tham số: `id` dịch vụ. Trả về: phong bì có `data` là mảng `{ tableName, count, activeCount, bindingCode }` chỉ gồm bảng có count > 0 (`Transaction` · `PartnerReceipt` · `HotelServiceBinding`; `activeCount` > 0 ⇒ đang gán cấu hình, máy chủ chặn
   * ngừng / xoá BOUND_TO_CONFIG); rỗng = không còn tham chiếu / Id không còn. Id của khách sạn khác ⇒ 403. Chỉ đọc, không nhật ký.
   */
  countReferences(id: number): Observable<ApiResponseData<ServiceReferenceCountDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ServiceReferenceCountDTO[]>>(`${this.url}/CountReferences/${id}`));
  }

  /**
   * Đếm tham chiếu theo TỪNG DÒNG đã chọn (POST /CountReferencesBatch, quyền Index, tối đa 100 Id): nuôi hộp xác nhận «Đặt Ngừng sử dụng hàng loạt» (recipe fe-patterns §B24).
   * Tham số: `ids` Id các dòng đã chọn. Trả về: phong bì có `data` là mảng `{ id, code, name, count, activeCount, bindingCode }` chỉ gồm dòng ĐANG Sử dụng có count > 0 (rỗng = không bị cản); có Id khách sạn khác ⇒ 403 cả lô.
   * Chỉ đọc (POST vì thân mang danh sách Id) ⇒ pipe mặc định.
   */
  countReferencesBatch(ids: number[]): Observable<ApiResponseData<ServiceBatchReferenceCountDTO[]>> {
    const body: BatchActionRequest<unknown> = { selectedIds: ids };
    return this.applyDefaultPipe(this.http.post<ApiResponseData<ServiceBatchReferenceCountDTO[]>>(`${this.url}/CountReferencesBatch`, body));
  }

  /**
   * Đặt Sử dụng hàng loạt (POST /BatchActivate, quyền Edit): bật `Status` từng dòng, dòng đã Sử dụng được bỏ qua; loại cha / kho xuất Ngừng sử dụng ⇒ PARENT_INACTIVE_REENABLE / WAREHOUSE_INACTIVE_REENABLE (hiện ở bảng kết quả).
   * Tham số: `ids` Id các dòng đã chọn; `note` ghi chú (tuỳ chọn). Trả về: phong bì có `data` là BulkResult (kết quả từng dòng) để màn báo cáo qua BulkResultDialog khi có lỗi.
   */
  batchActivate(ids: number[], note?: string): Observable<ApiResponseData<BulkResult>> {
    return this.batchAction('/BatchActivate', { selectedIds: ids, note });
  }

  /**
   * Đặt Ngừng sử dụng hàng loạt (POST /BatchDeactivate, quyền Edit): tắt `Status` từng dòng, dòng đã Ngừng sử dụng được bỏ qua; dòng đang gán cấu hình bị chặn BOUND_TO_CONFIG (R-02-10-36, hiện ở bảng kết quả).
   * Máy chủ KHÔNG ép cờ xác nhận — bước đếm tham chiếu + hộp xác nhận là của giao diện. Tham số: `ids`; `note`. Trả về: phong bì có `data` là BulkResult.
   */
  batchDeactivate(ids: number[], note?: string): Observable<ApiResponseData<BulkResult>> {
    return this.batchAction('/BatchDeactivate', { selectedIds: ids, note });
  }

  /**
   * Đổi THUẾ SUẤT hàng loạt (POST /BatchSetTaxRate, quyền ChangePricing; R-02-10-10): đặt `TaxRate` = `value` cho mọi dòng chọn. `value` ngoài 0–100 hoặc > 2 chữ số thập phân ⇒ máy chủ từ chối cả lô (TAX_RATE_INVALID), không ghi;
   * dòng Payment ⇒ bỏ qua kèm lý do PAYMENT_SERVICE (bảng kết quả); dòng đã đúng giá trị ⇒ bỏ qua. Nhật ký lô = MỘT dòng tổng kết. Tham số: `ids` Id các dòng đã chọn; `value` phần trăm mới. Trả về: phong bì có `data` là BulkResult.
   */
  batchSetTaxRate(ids: number[], value: number): Observable<ApiResponseData<BulkResult>> {
    const body: ServiceBatchRateRequest = { selectedIds: ids, value };
    return this.batchAction('/BatchSetTaxRate', body);
  }

  /** Đổi PHÍ DỊCH VỤ hàng loạt (POST /BatchSetServiceCharge, quyền ChangePricing; R-02-10-11): như `batchSetTaxRate` nhưng cho `ServiceCharge` (SERVICE_CHARGE_RANGE). Tham số: `ids`; `value` phần trăm mới. Trả về: phong bì có `data` là BulkResult. */
  batchSetServiceCharge(ids: number[], value: number): Observable<ApiResponseData<BulkResult>> {
    const body: ServiceBatchRateRequest = { selectedIds: ids, value };
    return this.batchAction('/BatchSetServiceCharge', body);
  }

  /**
   * Đổi giá, thuế, phí của MỘT dịch vụ Revenue (PUT /ChangePricing, quyền ChangePricing; R-02-10-15…17): máy chủ ghi MỘT dòng nhật ký cho mỗi trường đổi; không trường nào đổi ⇒ không ghi. LỆNH GHI ⇒ pipe không retry.
   * Tham số: `payload` thân đã dựng (`buildPricingPayload`). Trả về: phong bì có `data` là ServiceDTO mới.
   */
  changePricing(payload: ChangePricingPayload): Observable<ApiResponseData<ServiceDTO>> {
    return this.applyMutationPipe(this.http.put<ApiResponseData<ServiceDTO>>(this.url + '/ChangePricing', payload));
  }

  /**
   * Nạp danh sách loại dịch vụ cho ô chọn của hộp THÊM (GET /SearchServiceTypes, quyền Index): tối đa 50 mục theo Mã; mỗi mục mang Nature / PaymentKind / RequireRoom để dựng bố cục hộp (R-02-10-7).
   * Tham số: `key` chuỗi tìm theo mã / tên (≤ 100 ký tự); `activeOnly` chỉ loại đang Sử dụng (hộp THÊM = true). Trả về: phong bì có `data` là mảng `ServiceTypeOptionDTO`.
   */
  searchServiceTypes(key = '', activeOnly = true): Observable<ApiResponseData<ServiceTypeOptionDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ServiceTypeOptionDTO[]>>(this.url + '/SearchServiceTypes', this.appCommon.getHeaders({ key, activeOnly })));
  }

  /**
   * Nạp MỌI loại dịch vụ của khách sạn (kể cả đã ngừng — `ActiveOnly` mặc định false) cho ô lọc cột Loại dịch vụ nạp sẵn khi mở màn (GET /SearchServiceTypes, quyền Index): tối đa 50 mục theo Mã (dev 2026-12-24 chốt review UX S7).
   * Trả về: phong bì có `data` là mảng `{ id, code, name, displayName }`. Lệnh ĐỌC nên dùng pipe mặc định.
   */
  searchServiceTypeFilter(): Observable<ApiResponseData<ServiceTypeOptionDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ServiceTypeOptionDTO[]>>(this.url + '/SearchServiceTypes', this.appCommon.getHeaders({ key: '' })));
  }

  /** Đơn vị tính của khách sạn của vai trò (GET /SearchUnits, quyền Index; danh mục theo khách sạn — A-97): mọi đơn vị kể cả Ngừng sử dụng, Tên tăng dần — nuôi ô «Đơn vị tính» và ô lọc cột Đơn vị. Chỉ đọc. */
  searchUnits(): Observable<ApiResponseData<UnitOption[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<UnitOption[]>>(this.url + '/SearchUnits'));
  }

  /** Nạp kho xuất đang Sử dụng của khách sạn (GET /SearchWarehouses, quyền Index; ≤ 50 mục theo Mã) cho danh sách đầu của ô «Kho xuất khi bán». Tham số: `key` từ khoá. Trả về: phong bì có `data` là mảng `ServiceWarehouseOptionDTO`. */
  searchWarehouses(key = ''): Observable<ApiResponseData<ServiceWarehouseOptionDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ServiceWarehouseOptionDTO[]>>(this.url + '/SearchWarehouses', this.appCommon.getHeaders({ key })));
  }

  /**
   * Nạp các mức THUẾ đang Sử dụng của khách sạn (GET /SearchTaxLevels, quyền Index; theo Percentage tăng dần): nuôi ô «Chọn từ danh mục» của Thuế suất và cảnh báo mềm M7 (R-02-10-13).
   * Trả về GIÁ TRỊ phần trăm, KHÔNG Id (prep-prompt mục 5). Trả về: phong bì có `data` là mảng `{ percentage, displayName }`.
   */
  searchTaxLevels(): Observable<ApiResponseData<ServiceRateLevelDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ServiceRateLevelDTO[]>>(this.url + '/SearchTaxLevels'));
  }

  /** Nạp các mức PHÍ DỊCH VỤ đang Sử dụng của khách sạn (GET /SearchChargeLevels, quyền Index): nuôi ô «Chọn từ danh mục» của Phí dịch vụ. Trả về: phong bì có `data` là mảng `{ percentage, displayName }`. */
  searchChargeLevels(): Observable<ApiResponseData<ServiceRateLevelDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ServiceRateLevelDTO[]>>(this.url + '/SearchChargeLevels'));
  }

  /** Mức thuế / phí mặc định của khách sạn để điền sẵn lúc THÊM dịch vụ Revenue (GET /GetCreateDefaults, quyền Index; R-02-10-12; null khi cột trống). Trả về: phong bì có `data` là `{ defaultTaxRate, defaultServiceCharge }`. */
  getCreateDefaults(): Observable<ApiResponseData<ServiceCreateDefaultsDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ServiceCreateDefaultsDTO>>(this.url + '/GetCreateDefaults'));
  }
}
