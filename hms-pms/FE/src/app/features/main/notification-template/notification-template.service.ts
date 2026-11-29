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
import {
  NotificationTemplateBatchReferenceCount, NotificationTemplateCommand, NotificationTemplateDTO, NotificationTemplatePreview,
  NotificationTemplateReferenceCount, NotificationTriggerCatalog,
} from './notification-template.model';

/** Thân Tắt hàng loạt: yêu cầu lô của khung + cờ xác nhận riêng của module (R-14-01-37). */
type DeactivateRequest = BatchActionRequest<unknown> & { confirmInUse: boolean };

/** Dịch vụ HTTP của màn Mẫu thông báo — `/api/main/NotificationTemplate`. Máy chủ chỉ trả / ghi mẫu của khách sạn đang mở (không gửi `HotelId`). */
@Injectable()
export class NotificationTemplateService extends BaseCrudService<NotificationTemplateDTO, NotificationTemplateCommand> {
  constructor(
    http: HttpClient,
    appClientSettings: AppClientSettings,
    appCommon: AppCommonService,
  ) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/NotificationTemplate');
  }

  /** Số đếm của hàng chip trạng thái. */
  count(params: Record<string, unknown> = {}): Observable<ApiResponseData<StatusCountRow[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<StatusCountRow[]>>(this.url + '/Count', this.appCommon.getHeaders(params)));
  }

  /** Danh mục cố định loại thông báo, kênh và biến. */
  catalog(): Observable<ApiResponseData<NotificationTriggerCatalog[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<NotificationTriggerCatalog[]>>(this.url + '/Catalog'));
  }

  /** Xem trước chữ đang nhập (không ghi gì). */
  preview(body: object): Observable<ApiResponseData<NotificationTemplatePreview>> {
    return this.applyDefaultPipe(this.http.post<ApiResponseData<NotificationTemplatePreview>>(this.url + '/Preview', body));
  }

  /** Đếm bản ghi dùng mẫu theo từng bảng (trước khi xoá). */
  countReferences(id: number): Observable<ApiResponseData<NotificationTemplateReferenceCount[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<NotificationTemplateReferenceCount[]>>(`${this.url}/CountReferences/${id}`));
  }

  /** Đếm quy tắc hoạt động theo từng mẫu đã chọn (trước khi Tắt hàng loạt). */
  countReferencesBatch(ids: number[]): Observable<ApiResponseData<NotificationTemplateBatchReferenceCount[]>> {
    const body: BatchActionRequest<unknown> = { selectedIds: ids };
    return this.applyDefaultPipe(this.http.post<ApiResponseData<NotificationTemplateBatchReferenceCount[]>>(`${this.url}/CountReferencesBatch`, body));
  }

  /** Bật hàng loạt các mẫu đã chọn (POST BatchActivate). */
  batchActivate(ids: number[], note?: string): Observable<ApiResponseData<BulkResult>> {
    return this.batchAction('/BatchActivate', { selectedIds: ids, note });
  }

  /** `confirmInUse` chỉ true sau khi người dùng đã bấm Xác nhận ở hộp M7 — thiếu cờ mà còn quy tắc dùng thì máy chủ không ghi dòng nào. */
  batchDeactivate(ids: number[], confirmInUse: boolean): Observable<ApiResponseData<BulkResult>> {
    const body: DeactivateRequest = { selectedIds: ids, confirmInUse };
    return this.batchAction('/BatchDeactivate', body);
  }
}
