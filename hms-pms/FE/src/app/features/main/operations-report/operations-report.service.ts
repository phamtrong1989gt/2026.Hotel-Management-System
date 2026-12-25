// operations-report.service.ts — extends BaseCrudService. baseUrl = serverAPI + feDomain.apiPrefix (/api/main) + '/OperationsReport' (api.yaml baseRoute api/main/OperationsReport; 18 endpoint).
// Module CHỈ ĐỌC (R-15-05-2): KHÔNG create / edit / delete / import / searchPaged. THEO KHÁCH SẠN (A-83, decisions #4): KHÔNG có HotelId ở hàm nào — máy chủ suy từ vai trò.
// Đọc (GetContext · GetPartners · 9 báo cáo / danh sách · 3 chi tiết) qua pipe mặc định. Xuất (POST Export) lấy NGUYÊN phản hồi (blob) + lỗi HTTP thô (RAW_ERROR): máy chủ trả JSON khi từ chối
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
  OperationsReportArrivalPageDTO, OperationsReportArrivalRowDTO, OperationsReportCityLedgerDetailRowDTO, OperationsReportCityLedgerRowDTO, OperationsReportContextDTO,
  OperationsReportDailyFlashDTO, OperationsReportDashboardDTO, OperationsReportDepositBillDTO, OperationsReportDepositRowDTO, OperationsReportGuestLedgerRowDTO,
  OperationsReportInternalControlDTO, OperationsReportOptionDTO, OperationsReportOutputCommand, OperationsReportPageDTO, OperationsReportPrintDTO, OperationsReportStockMovementRowDTO,
  OperationsReportStockRowDTO,
} from './operations-report.model';
import type { ReportPdfFile } from '../../shared/report-pdf.util';
import type { OperationsReportOverviewDTO } from './parts/operations-dashboard.model';

@Injectable()
export class OperationsReportService extends BaseCrudService<OperationsReportArrivalRowDTO, OperationsReportOutputCommand> {
  constructor(
    http: HttpClient,
    appClientSettings: AppClientSettings,
    appCommon: AppCommonService,
  ) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/OperationsReport');
  }

  /** GET đọc qua pipe mặc định. */
  private read<T>(endpoint: string, params?: Record<string, unknown>): Observable<ApiResponseData<T>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<T>>(this.url + endpoint, params ? this.appCommon.getHeaders(params) : undefined));
  }

  /** Ngày hệ thống D, ngày mặc định, trần, ô lọc Loại phòng / Kho (GET /GetContext, quyền Index). */
  context(): Observable<ApiResponseData<OperationsReportContextDTO>> { return this.read('/GetContext'); }

  /** Đường dẫn GET /GetPartners cho ô `ct-select-for-api` (gửi `key` — BE nhận `Key` khi `Keyword` trống; lọc + phân trang ở máy chủ, review #47 minor 8). */
  get partnersUrl(): string { return this.url + '/GetPartners'; }

  /** Ô Đối tác của City Ledger (GET /GetPartners, quyền Index): Keyword · PageIndex · PageSize ≤ 100. */
  partners(params: Record<string, unknown>): Observable<ApiResponseData<OperationsReportOptionDTO[]>> { return this.read('/GetPartners', params); }

  /** Thẻ Guest Ledger (GET /GetGuestLedger, quyền Index). */
  guestLedger(params: Record<string, unknown>): Observable<ApiResponseData<OperationsReportPageDTO<OperationsReportGuestLedgerRowDTO>>> { return this.read('/GetGuestLedger', params); }

  /** Thẻ Tiền cọc nhận trước (GET /GetDeposits, quyền Index). */
  deposits(params: Record<string, unknown>): Observable<ApiResponseData<OperationsReportPageDTO<OperationsReportDepositRowDTO>>> { return this.read('/GetDeposits', params); }

  /** M2 bill có cọc của một đơn (GET /GetDepositDetail, quyền Detail). */
  depositDetail(params: Record<string, unknown>): Observable<ApiResponseData<OperationsReportDepositBillDTO[]>> { return this.read('/GetDepositDetail', params); }

  /** Thẻ City Ledger (GET /GetCityLedger, quyền Index). */
  cityLedger(params: Record<string, unknown>): Observable<ApiResponseData<OperationsReportPageDTO<OperationsReportCityLedgerRowDTO>>> { return this.read('/GetCityLedger', params); }

  /** M3 đơn còn nợ của một đối tác (GET /GetCityLedgerDetail, quyền Detail). */
  cityLedgerDetail(params: Record<string, unknown>): Observable<ApiResponseData<OperationsReportCityLedgerDetailRowDTO[]>> { return this.read('/GetCityLedgerDetail', params); }

  /** M4 Khách đến và đi (GET /GetArrivalDeparture, quyền Index). */
  arrivalDeparture(params: Record<string, unknown>): Observable<ApiResponseData<OperationsReportArrivalPageDTO>> { return this.read('/GetArrivalDeparture', params); }

  /** M5 phòng-đơn của một đơn khi Gom theo đơn (GET /GetArrivalDepartureRooms, quyền Index). */
  arrivalDepartureRooms(params: Record<string, unknown>): Observable<ApiResponseData<OperationsReportArrivalRowDTO[]>> { return this.read('/GetArrivalDepartureRooms', params); }

  /** M6 Báo cáo nhanh cuối ngày (GET /GetDailyFlash, quyền Index). */
  dailyFlash(params: Record<string, unknown>): Observable<ApiResponseData<OperationsReportDailyFlashDTO>> { return this.read('/GetDailyFlash', params); }

  /** M7 Tồn kho (GET /GetStock, quyền Index). */
  stock(params: Record<string, unknown>): Observable<ApiResponseData<OperationsReportPageDTO<OperationsReportStockRowDTO>>> { return this.read('/GetStock', params); }

  /** M8 biến động kho của một sản phẩm (GET /GetStockMovements, quyền Detail). */
  stockMovements(params: Record<string, unknown>): Observable<ApiResponseData<OperationsReportStockMovementRowDTO[]>> { return this.read('/GetStockMovements', params); }

  /** M9 Dashboard (GET /GetDashboard, quyền Index). */
  dashboard(params: Record<string, unknown>): Observable<ApiResponseData<OperationsReportDashboardDTO>> { return this.read('/GetDashboard', params); }

  /** M9 Gói B — Khách đến và đi, Tình trạng phòng, bộ đếm «Cần chú ý» (GET /GetOverview, quyền Index; từng nguồn máy chủ kiểm quyền riêng). */
  overview(params: Record<string, unknown>): Observable<ApiResponseData<OperationsReportOverviewDTO>> { return this.read('/GetOverview', params); }

  /** M10 Kiểm soát nội bộ (GET /GetInternalControl, quyền Index). */
  internalControl(params: Record<string, unknown>): Observable<ApiResponseData<OperationsReportInternalControlDTO>> { return this.read('/GetInternalControl', params); }

  /** Xuất Excel (POST /Export, quyền Export): tệp xlsx hoặc JSON từ chối (EXPORT_LIMIT · LOG_FAILED · lỗi bộ lọc). */
  exportReport(cmd: OperationsReportOutputCommand): Observable<HttpResponse<Blob>> {
    return this.http.post(this.url + '/Export', cmd, { responseType: 'blob', observe: 'response', context: new HttpContext().set(RAW_ERROR, true) });
  }

  /** In (POST /Print, quyền Print): máy chủ ghi nhật ký TRƯỚC rồi trả đầu báo cáo + mọi dòng (≤ 2.000; PRINT_LIMIT). */
  printReport(cmd: OperationsReportOutputCommand): Observable<ApiResponseData<OperationsReportPrintDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<OperationsReportPrintDTO>>(this.url + '/Print', cmd));
  }

  /** In ra PDF (POST /PrintPdf, quyền Print): máy chủ ghi nhật ký TRƯỚC, dựng ở Report Service rồi trả tệp trong phản hồi JSON; từ chối (PRINT_LIMIT · LOG_FAILED · dịch vụ báo cáo) ⇒ câu máy chủ. */
  printPdf(cmd: OperationsReportOutputCommand): Observable<ApiResponseData<ReportPdfFile>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ReportPdfFile>>(this.url + '/PrintPdf', cmd));
  }
}
