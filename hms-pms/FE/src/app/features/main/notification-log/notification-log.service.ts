// notification-log.service.ts — extends BaseCrudService. baseUrl = serverAPI + /api/main/NotificationLog (api.yaml baseRoute; 12 action — Controllers/NotificationLogController.cs).
// BaseCrudService cho sẵn searchPaged (GET SearchPaged — M1). KHÔNG create / edit / delete / export / import (R-14-04-4, DEV CHỐT 4).
// Lệnh ĐỌC qua pipe mặc định; lệnh GHI qua mutation pipe (không retry — Gửi lại an toàn nhờ RequestId; Chạy ngay an toàn nhờ DedupKey — R-14-05-24).
import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import {
  NotificationAlertDTO, NotificationAlertSummaryDTO, NotificationCountRow, NotificationLogCatalogDTO, NotificationLogDetailDTO, NotificationLogDTO,
  NotificationResendCommand, NotificationResendOtherCommand, NotificationResendResultDTO, NotificationRunNowResultDTO, NotificationScheduleDTO,
} from './notification-log.model';

@Injectable()
export class NotificationLogService extends BaseCrudService<NotificationLogDTO, never> {
  constructor(http: HttpClient, appClientSettings: AppClientSettings, appCommon: AppCommonService) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/NotificationLog');
  }

  /** GET với tham số truy vấn qua pipe đọc. */
  private read<T>(endpoint: string, params?: Record<string, unknown>): Observable<ApiResponseData<T>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<T>>(this.url + endpoint, params ? this.appCommon.getHeaders(params) : undefined));
  }

  /** POST lệnh ghi qua mutation pipe (không retry). */
  private send<T>(endpoint: string, body: unknown): Observable<ApiResponseData<T>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<T>>(this.url + endpoint, body));
  }

  /** Chip trạng thái M1 (GET /Count, Index). */
  count(params: Record<string, unknown> = {}): Observable<ApiResponseData<NotificationCountRow[]>> { return this.read('/Count', params); }
  /** Danh mục ô lọc (GET /Catalog, Index). */
  catalog(): Observable<ApiResponseData<NotificationLogCatalogDTO>> { return this.read('/Catalog'); }
  /** M2 chi tiết (GET /GetById/{id}, Detail). */
  detail(id: number): Observable<ApiResponseData<NotificationLogDetailDTO>> { return this.read(`/GetById/${id}`); }
  /** K74 Gửi lại (POST /Resend, Resend). */
  resend(cmd: NotificationResendCommand): Observable<ApiResponseData<NotificationResendResultDTO>> { return this.send('/Resend', cmd); }
  /** K74 Gửi lại tới địa chỉ khác (POST /ResendOther, Resend). */
  resendOther(cmd: NotificationResendOtherCommand): Observable<ApiResponseData<NotificationResendResultDTO>> { return this.send('/ResendOther', cmd); }
  /** M5 trạng thái quét (GET /GetSchedule, Schedule). */
  schedule(): Observable<ApiResponseData<NotificationScheduleDTO>> { return this.read('/GetSchedule'); }
  /** M6 Chạy ngay (POST /RunNow, RunNow). */
  runNow(): Observable<ApiResponseData<NotificationRunNowResultDTO>> { return this.send('/RunNow', {}); }
  /** M7 danh sách cảnh báo (GET /SearchAlerts, Alerts). */
  searchAlerts(params: Record<string, unknown>): Observable<ApiResponseData<NotificationAlertDTO[]>> { return this.read('/SearchAlerts', params); }
  /** M8 một cảnh báo (GET /GetAlert/{id}, Alerts). */
  alert(id: number): Observable<ApiResponseData<NotificationAlertDTO>> { return this.read(`/GetAlert/${id}`); }
  /** Huy hiệu + dải (GET /AlertSummary, Alerts). */
  alertSummary(): Observable<ApiResponseData<NotificationAlertSummaryDTO>> { return this.read('/AlertSummary'); }
  /** Đánh dấu đã xem (POST /MarkSeen, MarkSeen). */
  markSeen(): Observable<ApiResponseData<NotificationAlertSummaryDTO>> { return this.send('/MarkSeen', {}); }
}
