// shift-definition.service.ts — gọi API `api/main/ShiftDefinition` (api.yaml: SearchPaged · Count · GetById · GetNextOrder · CreateShiftDefinition · Edit · DeactivateShiftDefinition · ReactivateShiftDefinition · Export · ImportTemplate · Import).
// KHÔNG có xoá / hàng loạt (R-10-09-3). Lệnh GHI đi qua `applyMutationPipe` (KHÔNG retry — retry lệnh ghi = ghi trùng; chống trùng thật là RequestId ở máy chủ).

import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import type { StatusCountRow } from '@ui/status-chips';
import {
  CreateShiftDefinitionPayload, EditShiftDefinitionPayload, SetShiftDefinitionActivePayload,
  ShiftDefinitionCommand, ShiftDefinitionDTO, ShiftDefinitionNextOrderDTO, ShiftDefinitionSaveResultDTO,
} from './shift-definition.model';

@Injectable()
export class ShiftDefinitionService extends BaseCrudService<ShiftDefinitionDTO, ShiftDefinitionCommand> {
  constructor(
    http: HttpClient,
    appClientSettings: AppClientSettings,
    appCommon: AppCommonService,
  ) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/ShiftDefinition');
  }

  /** GET Count — hàng chip Tất cả · Đang dùng · Ngừng dùng (cột chip `isActive`). */
  count(params: Record<string, unknown> = {}): Observable<ApiResponseData<StatusCountRow[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<StatusCountRow[]>>(this.url + '/Count', this.appCommon.getHeaders(params)));
  }

  /** GET GetNextOrder — Thứ tự điền sẵn của hộp Thêm (lớn nhất + 1; R-10-09-9). */
  getNextOrder(): Observable<ApiResponseData<ShiftDefinitionNextOrderDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ShiftDefinitionNextOrderDTO>>(this.url + '/GetNextOrder'));
  }

  /** POST CreateShiftDefinition — Thêm ca (quyền RIÊNG Create). */
  createShiftDefinition(payload: CreateShiftDefinitionPayload): Observable<ApiResponseData<ShiftDefinitionSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ShiftDefinitionSaveResultDTO>>(this.url + '/CreateShiftDefinition', payload));
  }

  /** PUT Edit — Sửa ca (khoá lạc quan + ConfirmUsed). Tên khác `edit` của lớp nền (lệnh của lớp nền không mang RequestId / mốc). */
  editShiftDefinition(payload: EditShiftDefinitionPayload): Observable<ApiResponseData<ShiftDefinitionSaveResultDTO>> {
    return this.applyMutationPipe(this.http.put<ApiResponseData<ShiftDefinitionSaveResultDTO>>(this.url + '/Edit', payload));
  }

  /** POST DeactivateShiftDefinition — Ngừng dùng (quyền RIÊNG Deactivate; không hộp xác nhận). */
  deactivateShiftDefinition(payload: SetShiftDefinitionActivePayload): Observable<ApiResponseData<ShiftDefinitionSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ShiftDefinitionSaveResultDTO>>(this.url + '/DeactivateShiftDefinition', payload));
  }

  /** POST ReactivateShiftDefinition — Dùng lại (quyền RIÊNG Reactivate; không hộp xác nhận). */
  reactivateShiftDefinition(payload: SetShiftDefinitionActivePayload): Observable<ApiResponseData<ShiftDefinitionSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ShiftDefinitionSaveResultDTO>>(this.url + '/ReactivateShiftDefinition', payload));
  }
}
