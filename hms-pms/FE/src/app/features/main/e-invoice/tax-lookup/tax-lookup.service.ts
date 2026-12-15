// tax-lookup/tax-lookup.service.ts — gọi API `api/main/EInvoiceTaxLookup` (GetList · GetById · Create · Edit · Delete · Test). Đọc qua pipe mặc định; lệnh GHI qua pipe ghi (KHÔNG retry).
// [Bảo mật] Giá trị khoá chỉ đi trong body của POST / PUT, không đưa vào địa chỉ hay tham số.

import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import {
  CreateEInvoiceTaxLookupSourceCommand, EInvoiceTaxLookupSourceDTO, EInvoiceTaxLookupTestDTO, EditEInvoiceTaxLookupSourceCommand, TestEInvoiceTaxLookupCommand,
} from './tax-lookup.model';

@Injectable()
export class EInvoiceTaxLookupService extends BaseCrudService<EInvoiceTaxLookupSourceDTO, EditEInvoiceTaxLookupSourceCommand> {
  constructor(http: HttpClient, appClientSettings: AppClientSettings, appCommon: AppCommonService) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/EInvoiceTaxLookup');
  }

  /** GET GetList — mọi nguồn theo thứ tự gọi (không kèm tên khoá). */
  list(): Observable<ApiResponseData<EInvoiceTaxLookupSourceDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<EInvoiceTaxLookupSourceDTO[]>>(this.url + '/GetList'));
  }

  /** GET GetById/{id} — một nguồn cho hộp sửa (tên khoá đã lưu, không có giá trị). */
  detail(id: number): Observable<ApiResponseData<EInvoiceTaxLookupSourceDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<EInvoiceTaxLookupSourceDTO>>(this.url + '/GetById/' + id));
  }

  /** POST Create. */
  createSource(cmd: CreateEInvoiceTaxLookupSourceCommand): Observable<ApiResponseData<EInvoiceTaxLookupSourceDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<EInvoiceTaxLookupSourceDTO>>(this.url + '/Create', cmd));
  }

  /** PUT Edit. */
  editSource(cmd: EditEInvoiceTaxLookupSourceCommand): Observable<ApiResponseData<EInvoiceTaxLookupSourceDTO>> {
    return this.applyMutationPipe(this.http.put<ApiResponseData<EInvoiceTaxLookupSourceDTO>>(this.url + '/Edit', cmd));
  }

  /** DELETE Delete/{id}. */
  deleteSource(id: number): Observable<ApiResponseData<boolean>> {
    return this.applyMutationPipe(this.http.delete<ApiResponseData<boolean>>(this.url + '/Delete/' + id));
  }

  /** POST Test — máy chủ gọi thử một lần với mã số thuế nhập; không lưu gì ngoài kết quả lần thử của nguồn đã có. */
  test(cmd: TestEInvoiceTaxLookupCommand): Observable<ApiResponseData<EInvoiceTaxLookupTestDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<EInvoiceTaxLookupTestDTO>>(this.url + '/Test', cmd));
  }
}
