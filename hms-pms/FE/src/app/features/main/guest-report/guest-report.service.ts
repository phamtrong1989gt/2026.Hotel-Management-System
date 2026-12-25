// guest-report.service.ts — extends BaseCrudService. baseUrl = serverAPI + feDomain.apiPrefix (/api/main) + '/GuestReport' (api.yaml baseRoute api/main/GuestReport; 13 endpoint).
// Module CHỈ ĐỌC (R-15-14-1): KHÔNG create / edit / delete / import / searchPaged. THEO KHÁCH SẠN (A-83): KHÔNG có HotelId ở hàm nào — máy chủ suy từ vai trò.
// Đọc (GetContext · GetPartners · 6 báo cáo · GetOrderRows · GetOrderDetail) qua pipe mặc định. Xuất (POST Export) lấy NGUYÊN phản hồi (blob) + lỗi HTTP thô (RAW_ERROR): máy chủ trả JSON khi từ chối
// (EXPORT_LIMIT / LOG_FAILED…) ⇒ màn đọc câu lỗi. In (POST PrintPdf — máy chủ ghi nhật ký TRƯỚC) qua mutation pipe (không retry).

import { Injectable } from '@angular/core';
import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { RAW_ERROR } from '@core/http/error.interceptor';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import {
  GuestReportCancelPageDTO, GuestReportContextDTO, GuestReportGuestPageDTO, GuestReportOptionDTO, GuestReportOrderDetailDTO, GuestReportOrderPageDTO, GuestReportOrderRowDTO,
  GuestReportOutputCommand, GuestReportPaymentPageDTO, GuestReportPrintDTO, GuestReportServiceUsagePageDTO, GuestReportStayPageDTO,
} from './guest-report.model';
import type { ReportPdfFile } from '../../shared/report-pdf.util';

@Injectable()
export class GuestReportService extends BaseCrudService<GuestReportOrderRowDTO, GuestReportOutputCommand> {
  constructor(
    http: HttpClient,
    appClientSettings: AppClientSettings,
    appCommon: AppCommonService,
  ) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/GuestReport');
  }

  /** GET đọc qua pipe mặc định. */
  private read<T>(endpoint: string, params?: Record<string, unknown>): Observable<ApiResponseData<T>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<T>>(this.url + endpoint, params ? this.appCommon.getHeaders(params) : undefined));
  }

  /** Ngày hệ thống D, ngày mặc định, trần, ô lọc (GET /GetContext, quyền Index). */
  context(): Observable<ApiResponseData<GuestReportContextDTO>> { return this.read('/GetContext'); }

  /** Đường dẫn GET /GetPartners cho ô `ct-select-for-api-multi` (gửi `key` — BE nhận `Key` bí danh của `Keyword`; tìm + phân trang ở máy chủ). */
  get partnersUrl(): string { return this.url + '/GetPartners'; }

  /** Ô Đối tác — trang đầu (GET /GetPartners, quyền Index). */
  partners(params: Record<string, unknown>): Observable<ApiResponseData<GuestReportOptionDTO[]>> { return this.read('/GetPartners', params); }

  /** M1 F-15-14 (GET /GetGuestsByNationality, quyền Index). */
  guests(params: Record<string, unknown>): Observable<ApiResponseData<GuestReportGuestPageDTO>> { return this.read('/GetGuestsByNationality', params); }

  /** M2 F-15-15 (GET /GetCancelNoShow, quyền Index). */
  cancelNoShow(params: Record<string, unknown>): Observable<ApiResponseData<GuestReportCancelPageDTO>> { return this.read('/GetCancelNoShow', params); }

  /** M3 F-15-16 (GET /GetStayLength, quyền Index). */
  stayLength(params: Record<string, unknown>): Observable<ApiResponseData<GuestReportStayPageDTO>> { return this.read('/GetStayLength', params); }

  /** M4 F-15-17 (GET /GetServiceUsage, quyền Index). */
  serviceUsage(params: Record<string, unknown>): Observable<ApiResponseData<GuestReportServiceUsagePageDTO>> { return this.read('/GetServiceUsage', params); }

  /** M5 F-15-18 (GET /GetGuestPayments, quyền Index). */
  guestPayments(params: Record<string, unknown>): Observable<ApiResponseData<GuestReportPaymentPageDTO>> { return this.read('/GetGuestPayments', params); }

  /** M6 F-15-19 lần gọi đầu (GET /GetOrders, quyền Index). */
  orders(params: Record<string, unknown>): Observable<ApiResponseData<GuestReportOrderPageDTO>> { return this.read('/GetOrders', params); }

  /** M6 lật trang: tiền của đúng các đơn gửi lên (GET /GetOrderRows, quyền Index). */
  orderRows(params: Record<string, unknown>): Observable<ApiResponseData<GuestReportOrderRowDTO[]>> { return this.read('/GetOrderRows', params); }

  /** M7 hộp chi tiết một đơn (GET /GetOrderDetail, quyền Detail). */
  orderDetail(params: Record<string, unknown>): Observable<ApiResponseData<GuestReportOrderDetailDTO>> { return this.read('/GetOrderDetail', params); }

  /** Xuất Excel (POST /Export, quyền Export): tệp xlsx hoặc JSON từ chối (EXPORT_LIMIT · LOG_FAILED · lỗi bộ lọc). */
  exportReport(cmd: GuestReportOutputCommand): Observable<HttpResponse<Blob>> {
    return this.http.post(this.url + '/Export', cmd, { responseType: 'blob', observe: 'response', context: new HttpContext().set(RAW_ERROR, true) });
  }

  /** In (POST /Print, quyền Print): máy chủ ghi nhật ký TRƯỚC rồi trả đầu báo cáo + mọi dòng (≤ 2.000; PRINT_LIMIT). */
  printReport(cmd: GuestReportOutputCommand): Observable<ApiResponseData<GuestReportPrintDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<GuestReportPrintDTO>>(this.url + '/Print', cmd));
  }

  /** In ra PDF (POST /PrintPdf, quyền Print): máy chủ ghi nhật ký TRƯỚC, dựng ở Report Service rồi trả tệp trong phản hồi JSON; từ chối (PRINT_LIMIT · LOG_FAILED · dịch vụ báo cáo) ⇒ câu máy chủ. */
  printPdf(cmd: GuestReportOutputCommand): Observable<ApiResponseData<ReportPdfFile>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ReportPdfFile>>(this.url + '/PrintPdf', cmd));
  }
}
