// customer-ops.service.ts — 9 endpoint ĐỢT 2 (A-121) của `CustomerController.Erasure.cs` + ô tìm hồ sơ còn lại của hộp gộp (SearchPaged `excludeReadOnly` — decisions #44).
// TÁCH khỏi customer.service.ts để mỗi tệp giữ một việc (đợt 1 / đợt 2). baseUrl = serverAPI + /api/main/Customer (api.yaml). Mọi action là POST: thân lệnh mang lý do / số giấy tờ, không lên URL.
// Đọc (Check* / Preview*) qua pipe mặc định; GHI (Anonymize · AnonymizeBatch · RetryAnonymizeBatch · Merge · Copy) qua pipe mutation — KHÔNG tự thử lại (mã ý định do RequestIntent giữ).

import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import {
  CUSTOMER_MERGE_SEARCH_SIZE, CustomerAnonymizeBatchResult, CustomerAnonymizeCandidatePage, CustomerAnonymizeResult, CustomerCommand, CustomerCopyPreview, CustomerCopyResult, CustomerDTO,
  CustomerGateResult, CustomerMergeResult,
} from './customer.model';
import type {
  AnonymizeBatchPayload, AnonymizeBatchPreviewPayload, AnonymizeCustomerPayload, CopyCustomersPayload, MergeCustomerPayload, RetryAnonymizeBatchPayload,
} from './customer-ops.util';

@Injectable()
export class CustomerOpsService extends BaseCrudService<CustomerDTO, CustomerCommand> {
  /** Dựng gốc API khách từ `serverAPI`; không gọi mạng. */
  constructor(http: HttpClient, appClientSettings: AppClientSettings, appCommon: AppCommonService) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/Customer');
  }

  /** «Kiểm tra điều kiện» ẩn danh hoá (POST /CheckAnonymize, quyền Anonymize; GATE-11, không ghi). */
  checkAnonymize(command: AnonymizeCustomerPayload): Observable<ApiResponseData<CustomerGateResult>> {
    return this.applyDefaultPipe(this.http.post<ApiResponseData<CustomerGateResult>>(`${this.url}/CheckAnonymize`, command));
  }

  /** Ẩn danh hoá một khách (POST /Anonymize, quyền Anonymize; K71 — không hoàn tác). */
  anonymize(command: AnonymizeCustomerPayload): Observable<ApiResponseData<CustomerAnonymizeResult>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<CustomerAnonymizeResult>>(`${this.url}/Anonymize`, command));
  }

  /** Một lần quét «Lập danh sách» của lô (POST /PreviewAnonymizeBatch; 50 khách mỗi lần, không ghi). */
  previewAnonymizeBatch(command: AnonymizeBatchPreviewPayload): Observable<ApiResponseData<CustomerAnonymizeCandidatePage>> {
    return this.applyDefaultPipe(this.http.post<ApiResponseData<CustomerAnonymizeCandidatePage>>(`${this.url}/PreviewAnonymizeBatch`, command));
  }

  /** Ẩn danh hoá theo lô (POST /AnonymizeBatch; một RequestId gốc cho cả lệnh, máy chủ tự chia lô CF-10). */
  anonymizeBatch(command: AnonymizeBatchPayload): Observable<ApiResponseData<CustomerAnonymizeBatchResult>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<CustomerAnonymizeBatchResult>>(`${this.url}/AnonymizeBatch`, command));
  }

  /** «Thử lại dòng lỗi» của lô (POST /RetryAnonymizeBatch; lý do nhập lại). */
  retryAnonymizeBatch(command: RetryAnonymizeBatchPayload): Observable<ApiResponseData<CustomerAnonymizeBatchResult>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<CustomerAnonymizeBatchResult>>(`${this.url}/RetryAnonymizeBatch`, command));
  }

  /** «Kiểm tra điều kiện» gộp (POST /CheckMerge, quyền Merge; GATE-11 cho cả hai hồ sơ, không ghi). */
  checkMerge(command: MergeCustomerPayload): Observable<ApiResponseData<CustomerGateResult>> {
    return this.applyDefaultPipe(this.http.post<ApiResponseData<CustomerGateResult>>(`${this.url}/CheckMerge`, command));
  }

  /** Gộp hai hồ sơ (POST /Merge, quyền Merge; K72 — không hoàn tác). */
  merge(command: MergeCustomerPayload): Observable<ApiResponseData<CustomerMergeResult>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<CustomerMergeResult>>(`${this.url}/Merge`, command));
  }

  /** Xem trước sao chép (POST /PreviewCopy, quyền Copy; không ghi). */
  previewCopy(command: CopyCustomersPayload): Observable<ApiResponseData<CustomerCopyPreview>> {
    return this.applyDefaultPipe(this.http.post<ApiResponseData<CustomerCopyPreview>>(`${this.url}/PreviewCopy`, command));
  }

  /** Sao chép hồ sơ về khách sạn của vai trò (POST /Copy, quyền Copy; K69). */
  copy(command: CopyCustomersPayload): Observable<ApiResponseData<CustomerCopyResult>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<CustomerCopyResult>>(`${this.url}/Copy`, command));
  }

  /**
   * Ô tìm hồ sơ còn lại của hộp gộp: khách của khách sạn của vai trò, bỏ hồ sơ đã ẩn danh / đã gộp (`excludeReadOnly` — R-03-07-2/4, decisions #44).
   * POST /SearchPaged như danh sách khách (A-243): ô tìm nhận cả số giấy tờ nên từ khoá đi trong thân lệnh; `searchPaged` của lớp nền gọi GET, máy chủ không còn nhận.
   */
  searchMergeCandidates(term: string): Observable<ApiResponseData<CustomerDTO[]>> {
    return this.applyDefaultPipe(this.http.post<ApiResponseData<CustomerDTO[]>>(`${this.url}/SearchPaged`, { keyword: term, excludeReadOnly: true, pageIndex: 1, pageSize: CUSTOMER_MERGE_SEARCH_SIZE }));
  }
}
