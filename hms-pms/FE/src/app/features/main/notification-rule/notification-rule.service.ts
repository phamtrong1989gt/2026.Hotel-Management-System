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
import { NotificationRuleCatalog, NotificationRuleCommand, NotificationRuleDTO, NotificationRuleTemplateOption } from './notification-rule.model';

/** Thân Bật hàng loạt: yêu cầu lô của khung + cờ xác nhận riêng của module (R-14-02-74). */
type ActivateRequest = BatchActionRequest<unknown> & { confirmWarnings: boolean };

/** Dịch vụ HTTP của màn Quy tắc thông báo — `/api/main/NotificationRule`. Máy chủ chỉ trả / ghi quy tắc của khách sạn đang mở (không gửi `HotelId`). */
@Injectable()
export class NotificationRuleService extends BaseCrudService<NotificationRuleDTO, NotificationRuleCommand> {
  constructor(
    http: HttpClient,
    appClientSettings: AppClientSettings,
    appCommon: AppCommonService,
  ) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/NotificationRule');
  }

  /** Số đếm của hàng chip trạng thái. */
  count(params: Record<string, unknown> = {}): Observable<ApiResponseData<StatusCountRow[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<StatusCountRow[]>>(this.url + '/Count', this.appCommon.getHeaders(params)));
  }

  /** Danh mục cố định loại thông báo, kênh cho phép, luật số nhắc và giờ gửi. */
  catalog(): Observable<ApiResponseData<NotificationRuleCatalog[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<NotificationRuleCatalog[]>>(this.url + '/Catalog'));
  }

  /** Mẫu chọn được cho một loại + kênh (mẫu đang hoạt động; `currentTemplateId` = mẫu đang gắn khi sửa, hiện cả khi đã ngừng). */
  templateOptions(triggerCode: number, channel: number, currentTemplateId?: number | null): Observable<ApiResponseData<NotificationRuleTemplateOption[]>> {
    const params: Record<string, unknown> = { triggerCode, channel };
    if (currentTemplateId) params['currentTemplateId'] = currentTemplateId;
    return this.applyDefaultPipe(this.http.get<ApiResponseData<NotificationRuleTemplateOption[]>>(this.url + '/TemplateOptions', this.appCommon.getHeaders(params)));
  }

  /** `confirmWarnings` chỉ true sau khi người dùng đã bấm Xác nhận ở hộp cảnh báo — thiếu cờ mà có cảnh báo thì máy chủ không bật dòng nào. */
  batchActivate(ids: number[], confirmWarnings: boolean): Observable<ApiResponseData<BulkResult>> {
    const body: ActivateRequest = { selectedIds: ids, confirmWarnings };
    return this.batchAction('/BatchActivate', body);
  }

  /** Tắt hàng loạt các quy tắc đã chọn (POST BatchDeactivate), không cảnh báo. */
  batchDeactivate(ids: number[], note?: string): Observable<ApiResponseData<BulkResult>> {
    return this.batchAction('/BatchDeactivate', { selectedIds: ids, note });
  }
}
