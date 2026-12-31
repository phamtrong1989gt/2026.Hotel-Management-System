// channel-order.service.ts — gọi API `api/main/ChannelOrder` (api.yaml · Controllers/ChannelOrderController.cs). Không lời gọi nào mang mã khách sạn (A-83).
// Đọc qua `applyDefaultPipe`; lệnh ghi qua `applyMutationPipe` (KHÔNG retry).
import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import type { ChannelOrderActionDTO, ChannelOrderCountRow, ChannelOrderDetailDTO, ChannelOrderDTO, ChannelOrderPullDTO, ChannelOrderStatusDTO } from './channel-order.model';

@Injectable()
export class ChannelOrderService extends BaseCrudService<ChannelOrderDTO, never> {
  constructor(http: HttpClient, appClientSettings: AppClientSettings, appCommon: AppCommonService) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/ChannelOrder');
  }

  /** GET Count — số đơn theo trạng thái, cùng bộ lọc của lưới. */
  count(params: Record<string, unknown> = {}): Observable<ApiResponseData<ChannelOrderCountRow[]>> { return this.read('/Count', params); }
  /** GET GetStatus — tình trạng nhận đơn và danh sách nguồn. */
  status(): Observable<ApiResponseData<ChannelOrderStatusDTO>> { return this.read('/GetStatus'); }
  /** GET GetById — chi tiết một đơn (quyền Detail). */
  detail(id: number): Observable<ApiResponseData<ChannelOrderDetailDTO>> { return this.read(`/GetById/${id}`); }

  /** POST PullNow — trả khi kéo xong (quyền Pull). */
  pullNow(): Observable<ApiResponseData<ChannelOrderPullDTO>> { return this.send('/PullNow', {}); }
  /** POST Retry (quyền Handle). */
  retry(id: number): Observable<ApiResponseData<ChannelOrderActionDTO>> { return this.send('/Retry', { id }); }
  /** POST MarkHandled (quyền Handle). */
  markHandled(body: { id: number; reason: string; bookingCode?: string }): Observable<ApiResponseData<boolean>> { return this.send('/MarkHandled', body); }
  /** POST Ignore (quyền Handle). */
  ignore(body: { id: number; reason: string }): Observable<ApiResponseData<boolean>> { return this.send('/Ignore', body); }
  /** POST ApplyOverbook (quyền Overbook). */
  applyOverbook(body: { id: number; reason: string }): Observable<ApiResponseData<ChannelOrderActionDTO>> { return this.send('/ApplyOverbook', body); }

  /** GET qua đường đọc. */
  private read<T>(endpoint: string, params?: Record<string, unknown>): Observable<ApiResponseData<T>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<T>>(this.url + endpoint, params ? this.appCommon.getHeaders(params) : undefined));
  }

  /** POST lệnh ghi, không tự gửi lại. */
  private send<T>(endpoint: string, body: unknown): Observable<ApiResponseData<T>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<T>>(this.url + endpoint, body));
  }
}
