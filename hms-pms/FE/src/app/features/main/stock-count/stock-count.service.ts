// stock-count.service.ts — extends BaseCrudService. baseUrl = serverAPI + /api/main/StockCount (api.yaml baseRoute). BaseCrudService cho sẵn searchPaged (GET SearchPaged, quyền Index).
// Lệnh ghi đi qua MUTATION pipe (không retry — gửi lại an toàn nhờ requestId). KHÔNG create / edit / export / import chuẩn: phiếu có lệnh riêng (K60…K64).

import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import {
  AddStockCountLinePayload, ApproveStockCountPayload, CreateStockCountPayload, PostStockCountPayload, RejectStockCountPayload, RemoveStockCountLinePayload, SaveStockCountDraftPayload,
  SetStockCountThresholdPayload, StockCountDTO, StockCountDetailDTO, StockCountFormContextDTO, StockCountLineDTO, StockCountSaveResultDTO, StockCountSettingResultDTO, StockCountStatePayload,
} from './stock-count.model';

@Injectable()
export class StockCountService extends BaseCrudService<StockCountDTO, CreateStockCountPayload> {
  constructor(http: HttpClient, appClientSettings: AppClientSettings, appCommon: AppCommonService) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/StockCount');
  }

  /** Chip Trạng thái của M1 (GET /Count, quyền Index). */
  count(params: Record<string, unknown>): Observable<ApiResponseData<unknown[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<unknown[]>>(this.url + '/Count', this.appCommon.getHeaders(params)));
  }

  /** M4 — phiếu đã gửi duyệt (GET /SearchReview, quyền Index). */
  searchReview(params: Record<string, unknown>): Observable<ApiResponseData<StockCountDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<StockCountDTO[]>>(this.url + '/SearchReview', this.appCommon.getHeaders(params)));
  }

  /** Chip Trạng thái của M4 (GET /CountReview, quyền Index). */
  countReview(params: Record<string, unknown>): Observable<ApiResponseData<unknown[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<unknown[]>>(this.url + '/CountReview', this.appCommon.getHeaders(params)));
  }

  /** Đầu phiếu (GET /GetById/{id}, quyền Detail). */
  detail(id: number): Observable<ApiResponseData<StockCountDetailDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<StockCountDetailDTO>>(`${this.url}/GetById/${id}`));
  }

  /** Lưới dòng (GET /SearchLines, quyền Detail). */
  lines(params: Record<string, unknown>): Observable<ApiResponseData<StockCountLineDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<StockCountLineDTO[]>>(this.url + '/SearchLines', this.appCommon.getHeaders(params)));
  }

  /** Ngày hệ thống + kho + CF-21 + người xem (GET /GetFormContext, quyền Index). */
  formContext(): Observable<ApiResponseData<StockCountFormContextDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<StockCountFormContextDTO>>(this.url + '/GetFormContext'));
  }

  /** Đường dẫn ô chọn sản phẩm (`ct-select-for-api` tự gắn `?key=`). */
  get productSearchUrl(): string { return this.url + '/SearchProducts'; }

  /** K60 Lập phiếu (POST /Create, quyền Create). */
  createCount(payload: CreateStockCountPayload): Observable<ApiResponseData<StockCountSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<StockCountSaveResultDTO>>(this.url + '/Create', payload));
  }

  /** Lưu nháp (POST /SaveDraft, quyền Edit). */
  saveDraft(payload: SaveStockCountDraftPayload): Observable<ApiResponseData<StockCountSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<StockCountSaveResultDTO>>(this.url + '/SaveDraft', payload));
  }

  /** Thêm sản phẩm (POST /AddLine, quyền Edit). */
  addLine(payload: AddStockCountLinePayload): Observable<ApiResponseData<StockCountSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<StockCountSaveResultDTO>>(this.url + '/AddLine', payload));
  }

  /** Thêm mọi sản phẩm theo dõi kho (POST /AddAllLines, quyền Edit). */
  addAllLines(payload: StockCountStatePayload): Observable<ApiResponseData<StockCountSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<StockCountSaveResultDTO>>(this.url + '/AddAllLines', payload));
  }

  /** Bỏ dòng (POST /RemoveLine, quyền Edit). */
  removeLine(payload: RemoveStockCountLinePayload): Observable<ApiResponseData<StockCountSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<StockCountSaveResultDTO>>(this.url + '/RemoveLine', payload));
  }

  /** Lấy lại tồn (POST /RefreshStock, quyền Edit). */
  refreshStock(payload: StockCountStatePayload): Observable<ApiResponseData<StockCountSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<StockCountSaveResultDTO>>(this.url + '/RefreshStock', payload));
  }

  /** K62 Xoá phiếu nháp (POST /Delete có thân lệnh, quyền Delete). */
  deleteDraft(payload: StockCountStatePayload): Observable<ApiResponseData<StockCountSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<StockCountSaveResultDTO>>(this.url + '/Delete', payload));
  }

  /** K61 Ghi phiếu (POST /Post, quyền Post; lệnh KHÔNG mang tồn). */
  post(payload: PostStockCountPayload): Observable<ApiResponseData<StockCountSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<StockCountSaveResultDTO>>(this.url + '/Post', payload));
  }

  /** Xác nhận tồn mới và ghi lại (POST /ConfirmPost, quyền Post). */
  confirmPost(payload: PostStockCountPayload): Observable<ApiResponseData<StockCountSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<StockCountSaveResultDTO>>(this.url + '/ConfirmPost', payload));
  }

  /** K63 Duyệt (POST /Approve, quyền Approve). */
  approve(payload: ApproveStockCountPayload): Observable<ApiResponseData<StockCountSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<StockCountSaveResultDTO>>(this.url + '/Approve', payload));
  }

  /** K64 Từ chối (POST /Reject, quyền Reject). */
  reject(payload: RejectStockCountPayload): Observable<ApiResponseData<StockCountSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<StockCountSaveResultDTO>>(this.url + '/Reject', payload));
  }

  /** Đặt ngưỡng CF-21 (POST /SetThreshold, quyền StockSetting/Edit). */
  setThreshold(payload: SetStockCountThresholdPayload): Observable<ApiResponseData<StockCountSettingResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<StockCountSettingResultDTO>>(this.url + '/SetThreshold', payload));
  }
}
