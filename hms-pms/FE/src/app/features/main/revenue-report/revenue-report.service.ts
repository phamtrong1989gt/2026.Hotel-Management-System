// revenue-report.service.ts — extends BaseCrudService. baseUrl = serverAPI + feDomain.apiPrefix (/api/main) + '/RevenueReport' (api.yaml baseRoute api/main/RevenueReport; 17 endpoint).
// Module CHỈ ĐỌC (R-15-01-2): KHÔNG create / edit / delete / import / searchPaged. THEO KHÁCH SẠN (A-83, decisions #4): KHÔNG có HotelId ở hàm nào — máy chủ suy từ vai trò.
// Đọc (GetContext · GetPartners · GetClosedDays · 6 báo cáo · 3 chi tiết · đối chiếu hoá đơn) qua pipe mặc định. Xuất (POST Export, ExportReconciliation) lấy NGUYÊN phản hồi (blob) + lỗi HTTP thô (RAW_ERROR): máy chủ trả JSON khi từ chối
// (EXPORT_LIMIT / LOG_FAILED…) ⇒ màn đọc câu lỗi. In (POST PrintPdf) và Xem bản in (POST ViewPdf) — máy chủ ghi một dòng nhật ký TRƯỚC — qua mutation pipe (không retry).

import { Injectable } from '@angular/core';
import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { RAW_ERROR } from '@core/http/error.interceptor';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import {
  RevenueReportAdrRowDTO, RevenueReportClosedDayDTO, RevenueReportContextDTO, RevenueReportNightAuditDTO, RevenueReportOccupancyDetailRowDTO, RevenueReportOccupancyRowDTO,
  RevenueReportOptionDTO, RevenueReportOutputCommand, RevenueReportPageDTO, RevenueReportPrintDTO, RevenueReportRevparRowDTO, RevenueReportServiceRowDTO, RevenueReportSourceRowDTO,
  RevenueReportReconciliationDTO, RevenueReportReconciliationExportCommand, RevenueReportTransactionRowDTO,
} from './revenue-report.model';
import type { ReportPdfFile } from '../../shared/report-pdf.util';
import type { ReportViewSession } from '../../shared/report-view.util';

@Injectable()
export class RevenueReportService extends BaseCrudService<RevenueReportTransactionRowDTO, RevenueReportOutputCommand> {
  constructor(
    http: HttpClient,
    appClientSettings: AppClientSettings,
    appCommon: AppCommonService,
  ) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/RevenueReport');
  }

  /** GET đọc qua pipe mặc định. */
  private read<T>(endpoint: string, params?: Record<string, unknown>): Observable<ApiResponseData<T>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<T>>(this.url + endpoint, params ? this.appCommon.getHeaders(params) : undefined));
  }

  /** Ngày hệ thống, ngày mặc định, trần, ô lọc loại phòng / loại dịch vụ / nhóm nguồn khách, ngày Close mới nhất, cờ ROOM_DAY (GET /GetContext, quyền Index). */
  context(): Observable<ApiResponseData<RevenueReportContextDTO>> { return this.read('/GetContext'); }

  /** Ô lọc Đối tác của M9 (GET /GetPartners, quyền Index): Keyword · PartnerGroupIds · PageIndex · PageSize ≤ 100. */
  partners(params: Record<string, unknown>): Observable<ApiResponseData<RevenueReportOptionDTO[]>> { return this.read('/GetPartners', params); }

  /** Ô Ngày kinh doanh của M7 (GET /GetClosedDays, quyền Index): ngày có dòng Close, mới nhất trước. */
  closedDays(params: Record<string, unknown>): Observable<ApiResponseData<RevenueReportClosedDayDTO[]>> { return this.read('/GetClosedDays', params); }

  /** M1 Công suất phòng (GET /GetOccupancy, quyền Index). */
  occupancy(params: Record<string, unknown>): Observable<ApiResponseData<RevenueReportPageDTO<RevenueReportOccupancyRowDTO>>> { return this.read('/GetOccupancy', params); }

  /** M2 chi tiết Phòng bán (GET /GetOccupancyDetail, quyền Detail). */
  occupancyDetail(params: Record<string, unknown>): Observable<ApiResponseData<RevenueReportOccupancyDetailRowDTO[]>> { return this.read('/GetOccupancyDetail', params); }

  /** M3 ADR (GET /GetAdr, quyền Index). */
  adr(params: Record<string, unknown>): Observable<ApiResponseData<RevenueReportPageDTO<RevenueReportAdrRowDTO>>> { return this.read('/GetAdr', params); }

  /** M4 RevPAR (GET /GetRevpar, quyền Index). */
  revpar(params: Record<string, unknown>): Observable<ApiResponseData<RevenueReportPageDTO<RevenueReportRevparRowDTO>>> { return this.read('/GetRevpar', params); }

  /** M5 doanh thu theo nhóm dịch vụ (GET /GetServiceRevenue, quyền Index). */
  serviceRevenue(params: Record<string, unknown>): Observable<ApiResponseData<RevenueReportPageDTO<RevenueReportServiceRowDTO>>> { return this.read('/GetServiceRevenue', params); }

  /** M6 chi tiết giao dịch (GET /GetServiceRevenueDetail, quyền Detail). */
  serviceRevenueDetail(params: Record<string, unknown>): Observable<ApiResponseData<RevenueReportTransactionRowDTO[]>> { return this.read('/GetServiceRevenueDetail', params); }

  /** M7 báo cáo Night Audit một ngày (GET /GetNightAudit, quyền Index). */
  nightAudit(params: Record<string, unknown>): Observable<ApiResponseData<RevenueReportNightAuditDTO>> { return this.read('/GetNightAudit', params); }

  /** M7 bảng giao dịch trong ngày (GET /GetNightAuditTransactions, quyền Detail; cùng ReadMark của lần Xem). */
  nightAuditTransactions(params: Record<string, unknown>): Observable<ApiResponseData<RevenueReportTransactionRowDTO[]>> { return this.read('/GetNightAuditTransactions', params); }

  /** M9 doanh thu và số đêm theo nguồn khách (GET /GetRevenueBySource, quyền Index). */
  revenueBySource(params: Record<string, unknown>): Observable<ApiResponseData<RevenueReportPageDTO<RevenueReportSourceRowDTO>>> { return this.read('/GetRevenueBySource', params); }

  /** Xuất Excel (POST /Export, quyền Export): tệp xlsx hoặc JSON từ chối (EXPORT_LIMIT · LOG_FAILED · lỗi bộ lọc). */
  exportReport(cmd: RevenueReportOutputCommand): Observable<HttpResponse<Blob>> {
    return this.http.post(this.url + '/Export', cmd, { responseType: 'blob', observe: 'response', context: new HttpContext().set(RAW_ERROR, true) });
  }

  /** F-15-11 Đối chiếu doanh thu và hoá đơn (GET /GetReconciliation, quyền Reconciliation): bảng nhóm thuế suất + một trang bill chưa có hoá đơn. */
  reconciliation(params: Record<string, unknown>): Observable<ApiResponseData<RevenueReportReconciliationDTO>> { return this.read('/GetReconciliation', params); }

  /** Xuất đối chiếu (POST /ExportReconciliation, quyền ReconciliationExport): tệp xlsx hai trang tính hoặc JSON từ chối. */
  exportReconciliation(cmd: RevenueReportReconciliationExportCommand): Observable<HttpResponse<Blob>> {
    return this.http.post(this.url + '/ExportReconciliation', cmd, { responseType: 'blob', observe: 'response', context: new HttpContext().set(RAW_ERROR, true) });
  }

  /** In (POST /Print, quyền Print): máy chủ ghi nhật ký TRƯỚC rồi trả đầu báo cáo + mọi dòng (≤ 2.000; PRINT_LIMIT). */
  printReport(cmd: RevenueReportOutputCommand): Observable<ApiResponseData<RevenueReportPrintDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<RevenueReportPrintDTO>>(this.url + '/Print', cmd));
  }

  /** In ra PDF (POST /PrintPdf, quyền Print): máy chủ ghi nhật ký TRƯỚC, dựng ở Report Service rồi trả tệp trong phản hồi JSON; từ chối (PRINT_LIMIT · LOG_FAILED · dịch vụ báo cáo) ⇒ câu máy chủ. */
  printPdf(cmd: RevenueReportOutputCommand): Observable<ApiResponseData<ReportPdfFile>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ReportPdfFile>>(this.url + '/PrintPdf', cmd));
  }

  /** Xem bản in trên trình duyệt (POST /ViewPdf, quyền Print): cùng đường và nhật ký với In, nhưng máy chủ mở phiên xem ở Report Service và trả mã phiên. */
  viewPdf(cmd: RevenueReportOutputCommand): Observable<ApiResponseData<ReportViewSession>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ReportViewSession>>(this.url + '/ViewPdf', cmd));
  }
}
