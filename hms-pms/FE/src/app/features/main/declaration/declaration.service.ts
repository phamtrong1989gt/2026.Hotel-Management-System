// declaration.service.ts — extends BaseCrudService. baseUrl = serverAPI + feDomain.apiPrefix (/api/main) + '/Declaration' (api.yaml baseRoute api/main/Declaration; 21 action + SearchHistory).
// BaseCrudService CHO SẴN searchPaged (GET SearchPaged = lưới màn gộp). SearchExportable / SearchProcessing / SearchOverdue: máy chủ GIỮ, FE không còn gọi (đợt gộp 2026-12-13). KHÔNG create / edit / delete / import (R-07-01-49). THEO KHÁCH SẠN (A-83): KHÔNG có HotelId ở hàm nào.
// Lệnh ĐỌC qua pipe mặc định; lệnh GHI (Refresh, Export, Confirm, ReportError, Retry, Redeclare) và lệnh ghi nhật ký (Print) qua mutation pipe (không retry — gửi lại an toàn nhờ RequestId).
// Tải file (DownloadExport, ExportGuestList) lấy NGUYÊN phản hồi (blob) và lỗi HTTP thô (RAW_ERROR): máy chủ trả JSON khi từ chối ⇒ màn đọc câu lỗi.

import { Injectable } from '@angular/core';
import { HttpClient, HttpContext, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { RAW_ERROR } from '@core/http/error.interceptor';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import type { ReportPdfFile } from '../../shared/report-pdf.util';
import {
  DeclarationDetailDTO, DeclarationExportBatchDTO, DeclarationExportCommand, DeclarationExportResultDTO, DeclarationFilterDefaultsDTO, DeclarationGuestListCommand,
  DeclarationGuestListRowDTO, DeclarationHistoryDTO, DeclarationItemDTO, DeclarationOverdueCountsDTO, DeclarationPersonalDataItemDTO,
  DeclarationProcessAction, DeclarationProcessCommand, DeclarationProcessResultDTO, DeclarationRefreshCommand, DeclarationRefreshResultDTO,
} from './declaration.model';

/** Một ô đếm chip (`StatusCountDTO<EStayDeclarationStatus>` của lõi). */
export interface DeclarationCountRow { status: number | null; count: number; }

/** Endpoint của bốn lệnh xử lý (F-07-03). */
const PROCESS_ENDPOINT: Record<DeclarationProcessAction, string> = { confirm: '/Confirm', reportError: '/ReportError', retry: '/Retry', redeclare: '/Redeclare' };

@Injectable()
export class DeclarationService extends BaseCrudService<DeclarationItemDTO, never> {
  constructor(
    http: HttpClient,
    appClientSettings: AppClientSettings,
    appCommon: AppCommonService,
  ) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/Declaration');
  }

  /** GET với tham số truy vấn qua pipe đọc. */
  private read<T>(endpoint: string, params?: Record<string, unknown>): Observable<ApiResponseData<T>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<T>>(this.url + endpoint, params ? this.appCommon.getHeaders(params) : undefined));
  }

  /** POST lệnh ghi qua mutation pipe (không retry). */
  private send<T>(endpoint: string, body: unknown): Observable<ApiResponseData<T>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<T>>(this.url + endpoint, body));
  }

  /** Số đếm (GET /Count, quyền Index): hàng chip trạng thái (mọi bộ lọc trừ Status) và số «Xuất tất cả» (kèm `exportableOnly`). */
  count(params: Record<string, unknown> = {}): Observable<ApiResponseData<DeclarationCountRow[]>> { return this.read('/Count', params); }

  /** Thẻ đếm quá hạn toàn khách sạn (GET /GetOverdueCounts, quyền Index — R-07-04-15). */
  overdueCounts(): Observable<ApiResponseData<DeclarationOverdueCountsDTO>> { return this.read('/GetOverdueCounts'); }

  /** Ngày hệ thống, ngưỡng tuổi, giờ giữ file, đầu in (GET /GetFilterDefaults, quyền Index). */
  filterDefaults(): Observable<ApiResponseData<DeclarationFilterDefaultsDTO>> { return this.read('/GetFilterDefaults'); }

  /** M2 — chi tiết hồ sơ (GET /GetById/{id}, quyền Detail). */
  detail(id: number): Observable<ApiResponseData<DeclarationDetailDTO>> { return this.read(`/GetById/${id}`); }

  /** M2 — lịch sử trạng thái (GET /SearchHistory, quyền Index — R88): StayDeclarationId + phân trang. */
  searchHistory(params: { stayDeclarationId: number; pageIndex: number; pageSize: number }): Observable<ApiResponseData<DeclarationHistoryDTO[]>> { return this.read('/SearchHistory', params); }

  /** K44 Làm mới dữ liệu (POST /Refresh, quyền Index — decisions #8). */
  refresh(cmd: DeclarationRefreshCommand): Observable<ApiResponseData<DeclarationRefreshResultDTO>> { return this.send('/Refresh', cmd); }

  /** M4 — lô đã xuất (GET /SearchExports, quyền Index). */
  searchExports(params: Record<string, unknown>): Observable<ApiResponseData<DeclarationExportBatchDTO[]>> { return this.read('/SearchExports', params); }

  /** K45 Xuất file khai báo (POST /Export, quyền Export). */
  exportDeclaration(cmd: DeclarationExportCommand): Observable<ApiResponseData<DeclarationExportResultDTO>> { return this.send('/Export', cmd); }

  /** Tải file của lô (GET /DownloadExport/{id}, quyền Export): tệp XML hoặc JSON từ chối. */
  downloadExport(id: number): Observable<HttpResponse<Blob>> {
    return this.http.get(`${this.url}/DownloadExport/${id}`, { responseType: 'blob', observe: 'response', context: new HttpContext().set(RAW_ERROR, true) });
  }

  /** K46 / K47 / K48 / K49 (POST /Confirm · /ReportError · /Retry · /Redeclare — mỗi lệnh quyền riêng). */
  process(action: DeclarationProcessAction, cmd: DeclarationProcessCommand): Observable<ApiResponseData<DeclarationProcessResultDTO>> { return this.send(PROCESS_ENDPOINT[action], cmd); }

  /** M13…M15 — ba thẻ dữ liệu cá nhân (GET /SearchPersonalData, quyền Index): View 0 / 1 / 2. */
  searchPersonalData(params: Record<string, unknown>): Observable<ApiResponseData<DeclarationPersonalDataItemDTO[]>> { return this.read('/SearchPersonalData', params); }

  /** M16 — Xem (GET /SearchGuestList, quyền Index): `logView` true chỉ ở lần bấm Xem (decisions #16). */
  searchGuestList(cmd: DeclarationGuestListCommand): Observable<ApiResponseData<DeclarationGuestListRowDTO[]>> {
    return this.read('/SearchGuestList', cmd as unknown as Record<string, unknown>);
  }

  /** M16 — Xuất Excel (POST /ExportGuestList, quyền Export): tệp xlsx hoặc JSON từ chối. */
  exportGuestList(cmd: DeclarationGuestListCommand): Observable<HttpResponse<Blob>> {
    return this.http.post(this.url + '/ExportGuestList', cmd, { responseType: 'blob', observe: 'response', context: new HttpContext().set(RAW_ERROR, true) });
  }

  /** M16 — bản in PDF (POST /PrintGuestListPdf, quyền Export; máy chủ ghi một dòng nhật ký «In» rồi dựng tệp). */
  printGuestListPdf(cmd: DeclarationGuestListCommand): Observable<ApiResponseData<ReportPdfFile>> { return this.send('/PrintGuestListPdf', cmd); }
}
