// shift.service.ts — gọi 22 endpoint của `api/main/Shift` (api.yaml). Lệnh ghi qua mutation pipe (KHÔNG retry — mất phản hồi xử lý bằng RequestId); KHÔNG create / edit / delete / export của khung (BE không có).
import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import type { ReportPdfFile } from '../../shared/report-pdf.util';
import {
  ClosePayload, DecidePayload, ShiftCashLinesPageDTO, ShiftCashLinesQuery, ShiftCloseSheetDTO, EditOpeningPayload, ForceClosePayload, OpenShiftPayload, SaveSettingPayload, ShiftCloseRequestDTO, ShiftCurrentDTO, ShiftDTO, ShiftDifferenceResultDTO,
  ShiftOpenContextDTO, MinUserRef, ShiftReportDTO, ShiftSaveResultDTO, ShiftSettingDTO, ShiftSettingSaveResultDTO, ViewDifferencePayload, WithdrawPayload,
} from './shift.model';
import { lineQueryParams } from './shift.util';

@Injectable()
export class ShiftService extends BaseCrudService<ShiftDTO, OpenShiftPayload> {
  constructor(http: HttpClient, appClientSettings: AppClientSettings, appCommon: AppCommonService) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/Shift');
  }

  // ── Đọc ──
  /** Gọi API «Ca của tôi». */
  current(): Observable<ApiResponseData<ShiftCurrentDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ShiftCurrentDTO>>(this.url + '/GetCurrent'));
  }

  /** Gọi API phiếu đóng ca của ca đang mở (quyền Close). */
  closeSheet(): Observable<ApiResponseData<ShiftCloseSheetDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ShiftCloseSheetDTO>>(this.url + '/GetCloseSheet'));
  }

  /** Gọi API một trang chi tiết của một khoản trong «Tiền trong ca» (quyền Close, ca đang mở của chính mình): lọc theo cột, sắp, phân trang ở máy chủ. */
  cashLines(query: ShiftCashLinesQuery): Observable<ApiResponseData<ShiftCashLinesPageDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ShiftCashLinesPageDTO>>(this.url + '/GetCashLines', this.appCommon.getHeaders(lineQueryParams(query))));
  }

  /** Gọi API ngữ cảnh hộp Mở ca. */
  openContext(): Observable<ApiResponseData<ShiftOpenContextDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ShiftOpenContextDTO>>(this.url + '/GetOpenContext'));
  }

  /** Số ca theo trạng thái cho hàng chip của «Tất cả ca» (cùng bộ lọc với lưới, bỏ trạng thái). */
  count(params: Record<string, unknown>): Observable<ApiResponseData<{ status: number | null; count: number }[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<{ status: number | null; count: number }[]>>(this.url + '/Count', this.appCommon.getHeaders(params)));
  }

  /** Báo cáo bàn giao ca (M15). */
  report(id: number): Observable<ApiResponseData<ShiftReportDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ShiftReportDTO>>(`${this.url}/GetById/${id}`));
  }

  /** Báo cáo bàn giao ca ra PDF (POST ReportPdf, quyền Detail); máy chủ tự nạp danh sách giao dịch khi xin in kèm (R-10-05-30). */
  reportPdf(id: number, withAppendix: boolean): Observable<ApiResponseData<ReportPdfFile>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ReportPdfFile>>(this.url + '/ReportPdf', { id, withAppendix }));
  }

  /** Người có ca ở khách sạn đang làm việc (ô lọc «Người dùng» / «Chủ ca»). */
  searchUsers(): Observable<ApiResponseData<MinUserRef[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<MinUserRef[]>>(this.url + '/SearchUsers'));
  }

  /** Gọi API danh sách yêu cầu đóng ca. */
  searchCloseRequests(params: Record<string, unknown>): Observable<ApiResponseData<ShiftCloseRequestDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ShiftCloseRequestDTO[]>>(this.url + '/SearchCloseRequests', this.appCommon.getHeaders(params)));
  }

  /** Số yêu cầu đóng ca theo từng trạng thái (cùng bộ lọc với danh sách, bỏ lọc trạng thái) cho hàng chip. */
  countCloseRequests(params: Record<string, unknown>): Observable<ApiResponseData<{ status: number | null; count: number }[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<{ status: number | null; count: number }[]>>(this.url + '/CountCloseRequests', this.appCommon.getHeaders(params)));
  }

  /** Gọi API xem một yêu cầu đóng ca. */
  closeRequest(id: number): Observable<ApiResponseData<ShiftCloseRequestDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ShiftCloseRequestDTO>>(`${this.url}/GetCloseRequestById/${id}`));
  }

  /** Gọi API đọc tham số kiểm soát ca. */
  setting(): Observable<ApiResponseData<ShiftSettingDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ShiftSettingDTO>>(this.url + '/GetSetting'));
  }

  // ── Ghi (mọi lệnh mang requestId) ──
  /** Gọi API Mở ca. */
  open(payload: OpenShiftPayload): Observable<ApiResponseData<ShiftSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ShiftSaveResultDTO>>(this.url + '/Open', payload));
  }

  /** Gọi API Sửa tiền đầu ca (mang RequestId; không retry). */
  editOpening(payload: EditOpeningPayload): Observable<ApiResponseData<ShiftSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ShiftSaveResultDTO>>(this.url + '/EditOpening', payload));
  }

  /** Gọi lệnh Xem chênh lệch của chủ ca. */
  viewDifference(payload: ViewDifferencePayload): Observable<ApiResponseData<ShiftDifferenceResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ShiftDifferenceResultDTO>>(this.url + '/ViewDifference', payload));
  }

  /** Gọi API Xem chênh lệch của quản lý. */
  forceViewDifference(payload: ViewDifferencePayload): Observable<ApiResponseData<ShiftDifferenceResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ShiftDifferenceResultDTO>>(this.url + '/ForceViewDifference', payload));
  }

  /** Gọi API Đóng ca của chủ ca (mang ExpectedCashSeen và RequestId; không retry). */
  closeShift(payload: ClosePayload): Observable<ApiResponseData<ShiftSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ShiftSaveResultDTO>>(this.url + '/Close', payload));
  }

  /** Gọi lệnh Rút yêu cầu đóng ca của dịch vụ. */
  withdrawClose(payload: WithdrawPayload): Observable<ApiResponseData<ShiftSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ShiftSaveResultDTO>>(this.url + '/WithdrawClose', payload));
  }

  /** Gọi API Duyệt yêu cầu đóng ca. */
  approve(payload: DecidePayload): Observable<ApiResponseData<ShiftSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ShiftSaveResultDTO>>(this.url + '/Approve', payload));
  }

  /** Gọi API Từ chối yêu cầu đóng ca. */
  reject(payload: DecidePayload): Observable<ApiResponseData<ShiftSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ShiftSaveResultDTO>>(this.url + '/Reject', payload));
  }

  /** Gọi API Đóng cưỡng bức. */
  forceClose(payload: ForceClosePayload): Observable<ApiResponseData<ShiftSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ShiftSaveResultDTO>>(this.url + '/ForceClose', payload));
  }

  /** Gọi API lưu sáu tham số kiểm soát ca. */
  saveSetting(payload: SaveSettingPayload): Observable<ApiResponseData<ShiftSettingSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ShiftSettingSaveResultDTO>>(this.url + '/SaveSetting', payload));
  }
}
