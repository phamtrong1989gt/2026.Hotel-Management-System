// shift-cash-movement.service.ts — gọi 8 endpoint của `api/main/ShiftCashMovement` (api.yaml). Lệnh ghi qua mutation pipe (KHÔNG retry — mất phản hồi xử lý bằng RequestId); KHÔNG create / edit / delete / export của khung (BE không có).
import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import { AddPayload, DecidePayload, ShiftCashMovementContextDTO, ShiftCashMovementItemDTO, ShiftCashMovementSaveResultDTO, VoidPayload } from './shift-cash-movement.model';

@Injectable()
export class ShiftCashMovementService extends BaseCrudService<ShiftCashMovementItemDTO, AddPayload> {
  constructor(http: HttpClient, appClientSettings: AppClientSettings, appCommon: AppCommonService) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/ShiftCashMovement');
  }

  // ── Đọc ──
  /** Ngữ cảnh trang: ca chưa đóng của tôi + số khoản chờ xác nhận (không số tiền). */
  context(): Observable<ApiResponseData<ShiftCashMovementContextDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ShiftCashMovementContextDTO>>(this.url + '/GetContext'));
  }

  /** Bảng «Chi chờ xác nhận» (M1 tab 2). */
  searchPending(params: Record<string, unknown>): Observable<ApiResponseData<ShiftCashMovementItemDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ShiftCashMovementItemDTO[]>>(this.url + '/SearchPending', this.appCommon.getHeaders(params)));
  }

  /** Một khoản (M5). */
  movement(id: number): Observable<ApiResponseData<ShiftCashMovementItemDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ShiftCashMovementItemDTO>>(`${this.url}/GetById/${id}`));
  }

  // ── Ghi (mọi lệnh mang requestId) ──
  /** K32 Ghi khoản. */
  add(payload: AddPayload): Observable<ApiResponseData<ShiftCashMovementSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ShiftCashMovementSaveResultDTO>>(this.url + '/Add', payload));
  }

  /** K33 Huỷ khoản. */
  voidMovement(payload: VoidPayload): Observable<ApiResponseData<ShiftCashMovementSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ShiftCashMovementSaveResultDTO>>(this.url + '/Void', payload));
  }

  /** K34 Xác nhận khoản chi. */
  confirm(payload: DecidePayload): Observable<ApiResponseData<ShiftCashMovementSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ShiftCashMovementSaveResultDTO>>(this.url + '/Confirm', payload));
  }

  /** K35 Từ chối khoản chi. */
  reject(payload: DecidePayload): Observable<ApiResponseData<ShiftCashMovementSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ShiftCashMovementSaveResultDTO>>(this.url + '/Reject', payload));
  }
}
