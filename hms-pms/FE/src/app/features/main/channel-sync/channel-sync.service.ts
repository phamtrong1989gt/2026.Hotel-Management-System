// channel-sync.service.ts — gọi API `api/main/ChannelSync` (api.yaml: Board · ReadChannel · Holds · Push · SearchLogs · LogUsers · GetLog). Không lời gọi nào mang mã khách sạn (A-83).
// `ReadChannel` và `Push` gọi sang Hotel Link (lâu, có tác dụng ngoài) ⇒ pipe ghi, KHÔNG tự gọi lại.

import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import type {
  ChannelSyncBoardDTO, ChannelSyncHoldsDTO, ChannelSyncLogDTO, ChannelSyncLogDetailDTO, ChannelSyncLogUserDTO, ChannelSyncPushCell, ChannelSyncPushDTO, ChannelSyncReadDTO,
} from './channel-sync.model';
import { logQueryOf } from './channel-sync.util';

/** Khoảng đang xem; `from` null = ngày hệ thống. */
export interface ChannelSyncRange { from: string | null; days: number; }

@Injectable()
export class ChannelSyncService extends BaseCrudService<ChannelSyncLogDTO, never> {
  constructor(
    http: HttpClient,
    appClientSettings: AppClientSettings,
    appCommon: AppCommonService,
  ) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/ChannelSync');
  }

  /** POST Board — số PMS theo loại phòng × đêm và dải số (không gọi Hotel Link). */
  board(range: ChannelSyncRange): Observable<ApiResponseData<ChannelSyncBoardDTO>> {
    return this.applyDefaultPipe(this.http.post<ApiResponseData<ChannelSyncBoardDTO>>(this.url + '/Board', range));
  }

  /** POST ReadChannel — số Hotel Link đang giữ. */
  readChannel(range: ChannelSyncRange): Observable<ApiResponseData<ChannelSyncReadDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ChannelSyncReadDTO>>(this.url + '/ReadChannel', range));
  }

  /** POST Holds — phòng đang giữ chỗ một đêm của một loại phòng. */
  holds(roomTypeId: number, date: string): Observable<ApiResponseData<ChannelSyncHoldsDTO>> {
    return this.applyDefaultPipe(this.http.post<ApiResponseData<ChannelSyncHoldsDTO>>(this.url + '/Holds', { roomTypeId, date }));
  }

  /** POST Push — đẩy đúng danh sách ô. */
  push(cells: ChannelSyncPushCell[]): Observable<ApiResponseData<ChannelSyncPushDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ChannelSyncPushDTO>>(this.url + '/Push', { cells }));
  }

  /** POST SearchLogs — nhật ký Hotel Link, lọc và phân trang ở máy chủ. */
  override searchPaged(params: Record<string, unknown>): Observable<ApiResponseData<ChannelSyncLogDTO[]>> {
    return this.applyDefaultPipe(this.http.post<ApiResponseData<ChannelSyncLogDTO[]>>(this.url + '/SearchLogs', logQueryOf(params)));
  }

  /** GET LogUsers — người đã chạy, cho ô lọc. */
  logUsers(): Observable<ApiResponseData<ChannelSyncLogUserDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ChannelSyncLogUserDTO[]>>(this.url + '/LogUsers'));
  }

  /** GET GetLog/{id} — một dòng kèm dữ liệu gửi nhận (quyền Detail). */
  getLog(id: number): Observable<ApiResponseData<ChannelSyncLogDetailDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ChannelSyncLogDetailDTO>>(`${this.url}/GetLog/${id}`));
  }
}
