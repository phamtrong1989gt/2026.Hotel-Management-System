// complaint.service.ts — gọi 21 trong 23 endpoint của api/main/Complaint (api.yaml; Controllers/ComplaintController.cs; Summary và SearchReservations còn ở máy chủ nhưng màn không gọi từ 2026-12-11). Đọc qua applyDefaultPipe; lệnh ghi qua applyMutationPipe (KHÔNG retry — mất phản hồi xử lý bằng RequestId).
import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import {
  AssignComplaintPayload, CompensateComplaintPayload, ComplaintCategoryOptionDTO, ComplaintCompensationContextDTO, ComplaintDetailDTO, ComplaintItemDTO, ComplaintReservationDTO,
  ComplaintSaveResultDTO, ComplaintStatePayload, ComplaintTransactionDTO, ComplaintUserOptionDTO, CreateComplaintPayload, EditComplaintPayload,
  LinkComplaintTransactionPayload, ReopenComplaintPayload, ResolveComplaintPayload, UnlinkComplaintTransactionPayload,
} from './complaint.model';

@Injectable()
export class ComplaintService extends BaseCrudService<ComplaintItemDTO, never> {
  /** Gắn đường gốc `api/main/Complaint`. */
  constructor(http: HttpClient, appClientSettings: AppClientSettings, appCommon: AppCommonService) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/Complaint');
  }

  /** M15 danh sách (tham số đã dựng bằng `toSearchQuery`: `status` là MẢNG ⇒ lặp khoá). */
  override searchPaged(params: Record<string, unknown>): Observable<ApiResponseData<ComplaintItemDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ComplaintItemDTO[]>>(this.url + '/SearchPaged', this.appCommon.getHeaders(params)));
  }

  /** Hàng chip trạng thái (mọi bộ lọc TRỪ trạng thái). */
  count(params: Record<string, unknown>): Observable<ApiResponseData<unknown[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<unknown[]>>(this.url + '/Count', this.appCommon.getHeaders(params)));
  }

  /** M9 chi tiết — nạp lại theo Id (quyền Detail). */
  detail(id: number): Observable<ApiResponseData<ComplaintDetailDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ComplaintDetailDTO>>(`${this.url}/GetById/${id}`));
  }

  /** M1 đơn đã chọn + phòng-đơn. */
  reservation(id: number): Observable<ApiResponseData<ComplaintReservationDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ComplaintReservationDTO>>(`${this.url}/GetReservation/${id}`));
  }

  /** Loại khiếu nại (đang Sử dụng + đã Ngừng mà còn được tham chiếu). */
  categoryOptions(): Observable<ApiResponseData<ComplaintCategoryOptionDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ComplaintCategoryOptionDTO[]>>(this.url + '/CategoryOptions'));
  }

  /** Đường dẫn đầy đủ của ô «Phòng / đơn» (`select-api` tự gửi `key`; rỗng ⇒ đơn đang ở, tối đa 20). */
  get reservationOptionsUrl(): string { return this.url + '/ReservationOptions'; }

  /** Người dùng của lõi (tham số `key`; rỗng ⇒ 20 người đầu). */
  searchAssignees(key: string): Observable<ApiResponseData<ComplaintUserOptionDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ComplaintUserOptionDTO[]>>(this.url + '/SearchAssignees', this.appCommon.getHeaders({ key })));
  }

  /** Đường dẫn đầy đủ của SearchAssignees cho ô `select-api` (ô tự gửi `key`). */
  get assigneeSearchUrl(): string { return this.url + '/SearchAssignees'; }

  /** M4 ngữ cảnh mở hộp ghi đền bù (quyền Compensate). */
  compensationContext(id: number): Observable<ApiResponseData<ComplaintCompensationContextDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ComplaintCompensationContextDTO>>(`${this.url}/GetCompensationContext/${id}`));
  }

  /** M6 giao dịch đền bù để gắn. */
  compensationCandidates(id: number): Observable<ApiResponseData<ComplaintTransactionDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ComplaintTransactionDTO[]>>(`${this.url}/CompensationCandidates/${id}`));
  }

  /** M13 giao dịch hoàn tiền để gắn. */
  refundCandidates(id: number): Observable<ApiResponseData<ComplaintTransactionDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<ComplaintTransactionDTO[]>>(`${this.url}/RefundCandidates/${id}`));
  }

  /** K51 Ghi khiếu nại (quyền Create). */
  createComplaint(payload: CreateComplaintPayload): Observable<ApiResponseData<ComplaintSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ComplaintSaveResultDTO>>(this.url + '/CreateComplaint', payload));
  }

  /** Sửa khiếu nại (quyền Edit). */
  editComplaint(payload: EditComplaintPayload): Observable<ApiResponseData<ComplaintSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ComplaintSaveResultDTO>>(this.url + '/Edit', payload));
  }

  /** Phân công (quyền Start). */
  assign(payload: AssignComplaintPayload): Observable<ApiResponseData<ComplaintSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ComplaintSaveResultDTO>>(this.url + '/Assign', payload));
  }

  /** K52 Bắt đầu xử lý (quyền Start). */
  start(payload: ComplaintStatePayload): Observable<ApiResponseData<ComplaintSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ComplaintSaveResultDTO>>(this.url + '/Start', payload));
  }

  /** K53 Đã xử lý xong (quyền Resolve). */
  resolve(payload: ResolveComplaintPayload): Observable<ApiResponseData<ComplaintSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ComplaintSaveResultDTO>>(this.url + '/Resolve', payload));
  }

  /** K54 Mở lại (quyền Reopen). */
  reopen(payload: ReopenComplaintPayload): Observable<ApiResponseData<ComplaintSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ComplaintSaveResultDTO>>(this.url + '/Reopen', payload));
  }

  /** K55 Ghi đền bù qua Folio (quyền Compensate). */
  compensate(payload: CompensateComplaintPayload): Observable<ApiResponseData<ComplaintSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ComplaintSaveResultDTO>>(this.url + '/Compensate', payload));
  }

  /** Gắn đền bù đã ghi (quyền Compensate). */
  linkCompensation(payload: LinkComplaintTransactionPayload): Observable<ApiResponseData<ComplaintSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ComplaintSaveResultDTO>>(this.url + '/LinkCompensation', payload));
  }

  /** Gỡ gắn đền bù (quyền Compensate). */
  unlinkCompensation(payload: UnlinkComplaintTransactionPayload): Observable<ApiResponseData<ComplaintSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ComplaintSaveResultDTO>>(this.url + '/UnlinkCompensation', payload));
  }

  /** Gắn hoàn tiền (quyền Compensate). */
  linkRefund(payload: LinkComplaintTransactionPayload): Observable<ApiResponseData<ComplaintSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ComplaintSaveResultDTO>>(this.url + '/LinkRefund', payload));
  }

  /** Gỡ gắn hoàn tiền (quyền Compensate). */
  unlinkRefund(payload: UnlinkComplaintTransactionPayload): Observable<ApiResponseData<ComplaintSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<ComplaintSaveResultDTO>>(this.url + '/UnlinkRefund', payload));
  }
}
