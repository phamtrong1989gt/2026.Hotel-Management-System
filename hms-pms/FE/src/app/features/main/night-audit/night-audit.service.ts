// night-audit.service.ts — extends BaseCrudService. baseUrl = serverAPI + feDomain.apiPrefix (/api/main) + '/NightAudit' (api.yaml baseRoute api/main/NightAudit; 19 endpoint).
// ĐỌC (pipe đọc, gọi lại an toàn): CurrentDate (Index) · PreviewClose / CloseIssues (CloseDay) · PreviewReopen / ReopenIssues (ReopenDay) · SearchPaged / CountByAction (Index) · GetById (Detail).
// GHI (pipe ghi): CloseDay · ReopenDay · SetDate — mang `requestId` theo ý định (lessons #22). KHÔNG Create / Edit / Delete (R-11-04-1): các hàm CRUD của lớp nền KHÔNG được gọi.
// ĐỢT 3 (A-135): PreviewSetDate / SetDateIssues (SetDate) · ScanInfo / ScanResult / ScanIssues (ScanIndex) · Scan / ScanDay (ScanRun) · ScanExport (ScanExport, tệp xlsx).
// THEO KHÁCH SẠN (H1, A-83): không tham số HotelId — vai trò chưa gắn khách sạn ⇒ 400 HOTEL_NOT_ASSIGNED (interceptor chung toast câu của máy chủ).

import { Injectable } from '@angular/core';
import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable, map } from 'rxjs';
import { RAW_ERROR } from '@core/http/error.interceptor';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import {
  CloseDayCommand, NightAuditActionCountDTO, NightAuditClosePreviewDTO, NightAuditCommandResultDTO, NightAuditCurrentDateDTO, NightAuditIssuePageDTO, NightAuditIssueQuery,
  NightAuditLogDetailDTO, NightAuditLogDTO, NightAuditReopenPreviewDTO, NightAuditScanCommand, NightAuditScanInfoDTO, NightAuditScanIssuePageDTO, NightAuditScanQuery,
  NightAuditScanResultDTO, NightAuditSetDatePreviewDTO, NightAuditSetDateQuery, ReopenDayCommand, SetDateCommand,
} from './night-audit.model';
import { actionCountRows } from './night-audit.util';

@Injectable()
export class NightAuditService extends BaseCrudService<NightAuditLogDTO, never> {
  /** Dựng service với địa chỉ gốc của controller NightAudit. */
  constructor(
    http: HttpClient,
    appClientSettings: AppClientSettings,
    appCommon: AppCommonService,
  ) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/NightAudit');
  }

  /**
   * Ngày hệ thống của khách sạn đang làm việc (GET /CurrentDate, quyền Index).
   * Trả về: phong bì có `data` là NightAuditCurrentDateDTO (`hasBusinessDate: false` khi khách sạn chưa có dòng).
   */
  currentDate(): Observable<ApiResponseData<NightAuditCurrentDateDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<NightAuditCurrentDateDTO>>(this.url + '/CurrentDate'));
  }

  /** Xem trước Đóng ngày — lượt MỚI (GET /PreviewClose, quyền CloseDay; không khoá, không ghi — R-11-02-6). */
  previewClose(query: NightAuditIssueQuery): Observable<ApiResponseData<NightAuditClosePreviewDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<NightAuditClosePreviewDTO>>(this.url + '/PreviewClose', this.appCommon.getHeaders(this.queryParams(query))));
  }

  /** Một trang Vướng của lượt xem trước Đóng ngày đang xem (GET /CloseIssues; bản lưu tạm hết hạn ⇒ `restarted`). */
  closeIssues(query: NightAuditIssueQuery): Observable<ApiResponseData<NightAuditIssuePageDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<NightAuditIssuePageDTO>>(this.url + '/CloseIssues', this.appCommon.getHeaders(this.queryParams(query))));
  }

  /** Lệnh Đóng ngày K23 (POST /CloseDay, quyền CloseDay). */
  closeDay(command: CloseDayCommand): Observable<ApiResponseData<NightAuditCommandResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<NightAuditCommandResultDTO>>(this.url + '/CloseDay', command));
  }

  /** Xem trước Mở lại ngày — lượt MỚI (GET /PreviewReopen, quyền ReopenDay; R-11-03-4…8). */
  previewReopen(query: NightAuditIssueQuery): Observable<ApiResponseData<NightAuditReopenPreviewDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<NightAuditReopenPreviewDTO>>(this.url + '/PreviewReopen', this.appCommon.getHeaders(this.queryParams(query))));
  }

  /** Một trang Vướng của lượt xem trước Mở lại ngày (GET /ReopenIssues). */
  reopenIssues(query: NightAuditIssueQuery): Observable<ApiResponseData<NightAuditIssuePageDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<NightAuditIssuePageDTO>>(this.url + '/ReopenIssues', this.appCommon.getHeaders(this.queryParams(query))));
  }

  /** Lệnh Mở lại ngày K24 (POST /ReopenDay, quyền ReopenDay). */
  reopenDay(command: ReopenDayCommand): Observable<ApiResponseData<NightAuditCommandResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<NightAuditCommandResultDTO>>(this.url + '/ReopenDay', command));
  }

  /** Trang nhật ký đóng ngày (GET /SearchPaged, quyền Index; lọc fromDate / toDate / actionFilter, sắp Id giảm dần — R-11-04-4…21). */
  override searchPaged(params: Record<string, unknown>): Observable<ApiResponseData<NightAuditLogDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<NightAuditLogDTO[]>>(this.url + '/SearchPaged', this.appCommon.getHeaders(params)));
  }

  /** Số đếm chip Loại (GET /CountByAction, quyền Index; cùng bộ lọc ngày, BỎ actionFilter) — đổi sang dòng đếm của hàng chip lõi (`[{ status, count }]`). */
  countByAction(params: Record<string, unknown>): Observable<ApiResponseData<unknown>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<NightAuditActionCountDTO>>(this.url + '/CountByAction', this.appCommon.getHeaders(params))).pipe(
      map((res) => ({ ...res, data: actionCountRows(res?.data) }) as ApiResponseData<unknown>),
    );
  }

  /** Một dòng nhật ký (GET /GetById/{id}, quyền Detail; khách sạn khác ⇒ 403, không có ⇒ «Dữ liệu không tồn tại»). */
  logById(id: number): Observable<ApiResponseData<NightAuditLogDetailDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<NightAuditLogDetailDTO>>(`${this.url}/GetById/${id}`));
  }

  /** Xem trước Sửa ngày hệ thống (GET /PreviewSetDate, quyền SetDate; `newDate` trống ⇒ chỉ phần đầu — R-11-05-4…11, 17). */
  previewSetDate(query: NightAuditSetDateQuery): Observable<ApiResponseData<NightAuditSetDatePreviewDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<NightAuditSetDatePreviewDTO>>(this.url + '/PreviewSetDate', this.appCommon.getHeaders(this.queryParams(query))));
  }

  /** Một trang Vướng của lượt xem trước Sửa ngày (GET /SetDateIssues; hết hạn ⇒ `restarted`). */
  setDateIssues(query: NightAuditSetDateQuery): Observable<ApiResponseData<NightAuditIssuePageDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<NightAuditIssuePageDTO>>(this.url + '/SetDateIssues', this.appCommon.getHeaders(this.queryParams(query))));
  }

  /** Lệnh Sửa ngày hệ thống K25 (POST /SetDate, quyền SetDate). */
  setDate(command: SetDateCommand): Observable<ApiResponseData<NightAuditCommandResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<NightAuditCommandResultDTO>>(this.url + '/SetDate', command));
  }

  /** Đầu màn Rà soát dữ liệu (GET /ScanInfo, quyền ScanIndex). */
  scanInfo(): Observable<ApiResponseData<NightAuditScanInfoDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<NightAuditScanInfoDTO>>(this.url + '/ScanInfo'));
  }

  /** Chạy rà soát (POST /Scan, quyền ScanRun; chạy đồng bộ — huỷ đăng ký ⇒ máy chủ dừng, không lưu). */
  scan(command: NightAuditScanCommand): Observable<ApiResponseData<NightAuditScanResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<NightAuditScanResultDTO>>(this.url + '/Scan', command));
  }

  /** Chạy lại riêng một ngày của lượt (POST /ScanDay, quyền ScanRun — R-11-06-26). */
  scanDay(scanRunId: string, date: string): Observable<ApiResponseData<NightAuditScanResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<NightAuditScanResultDTO>>(this.url + '/ScanDay', { scanRunId, date }));
  }

  /** Đọc lại kết quả tổng của lượt (GET /ScanResult, quyền ScanIndex). */
  scanResult(query: NightAuditScanQuery): Observable<ApiResponseData<NightAuditScanResultDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<NightAuditScanResultDTO>>(this.url + '/ScanResult', this.appCommon.getHeaders(this.queryParams(query))));
  }

  /** Một trang dòng vướng của lượt (GET /ScanIssues, quyền ScanIndex). */
  scanIssues(query: NightAuditScanQuery): Observable<ApiResponseData<NightAuditScanIssuePageDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<NightAuditScanIssuePageDTO>>(this.url + '/ScanIssues', this.appCommon.getHeaders(this.queryParams(query))));
  }

  /** Xuất Excel đúng phần đang hiển thị (POST /ScanExport, quyền ScanExport): tệp hoặc phong bì JSON từ chối (đọc ở nơi gọi). */
  scanExport(query: NightAuditScanQuery): Observable<HttpResponse<Blob>> {
    return this.http.post(this.url + '/ScanExport', query, { responseType: 'blob', observe: 'response', context: new HttpContext().set(RAW_ERROR, true) });
  }

  /** Tham số truy vấn xem trước: bỏ giá trị trống (máy chủ coi trống = không lọc / lượt mới). */
  private queryParams(query: object): Record<string, unknown> {
    return Object.fromEntries(Object.entries(query).filter(([, v]) => v !== null && v !== undefined && v !== ''));
  }
}
