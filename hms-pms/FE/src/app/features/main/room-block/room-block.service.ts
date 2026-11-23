// room-block.service.ts — extends BaseCrudService. baseUrl = serverAPI + feDomain.apiPrefix (/api/main) + '/RoomBlock' (api.yaml baseRoute api/main/RoomBlock; controller = tên module = entity).
// BaseCrudService CHO SẴN searchPaged (GET /searchpaged → SearchPaged) · exportRequest (Xuất Excel POST /Export) — KHÔNG override. KHÔNG Edit / Delete / GetById / Import (R-02-06-6; decisions #1 / #5): khoá CHỈ thêm và đóng.
// Module CHỈ thêm endpoint riêng của api.yaml mà màn THỰC SỰ gọi: Count (hàng chip) · GetSystemDate (ngày hệ thống, R-02-06-4) · CreateRoomBlock (K78) · ExtendRoomBlock (K79) · CloseRoomBlock (K80) · BatchCreate (khoá hàng loạt, quyền riêng).
// THEO KHÁCH SẠN (H1, A-83): KHÔNG có HotelId ở bất kỳ hàm nào — khách sạn do máy chủ suy từ vai trò (400 HOTEL_NOT_ASSIGNED / 403 do interceptor chung xử lý, fe-patterns §B26).

import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import { BulkResult } from '@core/models/bulk-result.model';
import type { StatusCountRow } from '@ui/status-chips';
import {
  CreateRoomBlockPayload, ExtendRoomBlockPayload, RoomBlockDTO, RoomBlockSaveResultDTO, RoomBlockSystemDateDTO,
} from './room-block.model';
import { buildBatchBody, buildCloseBody, type BlockFormValues } from './room-block.util';

@Injectable()
export class RoomBlockService extends BaseCrudService<RoomBlockDTO, CreateRoomBlockPayload> {
  constructor(
    http: HttpClient,
    appClientSettings: AppClientSettings,
    appCommon: AppCommonService,
  ) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/RoomBlock');
  }

  /**
   * Đếm cho HÀNG CHIP trạng thái (GET /Count, quyền Index): «Tất cả» + Đang hiệu lực + Đã đóng, trong phạm vi RoomId + lọc Loại đang bật. Tham số: bộ lọc đang áp (lớp nền đã bỏ cột chip `state` và phân trang; màn thêm `roomId`).
   * Trả về: phong bì có `data` là mảng `{ status: 0 | 1 | null, count }` (BE StatusCountBuilder.BuildAllValues).
   */
  count(params: Record<string, unknown> = {}): Observable<ApiResponseData<StatusCountRow[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<StatusCountRow[]>>(this.url + '/Count', this.appCommon.getHeaders(params)));
  }

  /** Đọc ngày hệ thống của khách sạn đang làm việc (GET /GetSystemDate, quyền Index; R-02-06-4): ô «Ngày bắt đầu» mặc định + chặn chọn ngày trước đó. Chưa có ngày hệ thống ⇒ phong bì lỗi «Khách sạn chưa có ngày hệ thống». Trả về: phong bì có `data.date`. */
  getSystemDate(): Observable<ApiResponseData<RoomBlockSystemDateDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<RoomBlockSystemDateDTO>>(this.url + '/GetSystemDate'));
  }

  /**
   * Khoá phòng (POST /CreateRoomBlock, quyền RIÊNG Create; K78): thân LUÔN đủ sáu trường. KHÔNG retry (mutation pipe). Tham số: `payload` thân lệnh đã dựng bằng `buildCreatePayload`.
   * Trả về: phong bì — `status true` kèm `data.warnings` / `isDuplicate`; `status false` kèm câu lỗi (và `data.resultCode = 'ERR-STATE'` khi xung đột trạng thái).
   */
  createRoomBlock(payload: CreateRoomBlockPayload): Observable<ApiResponseData<RoomBlockSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<RoomBlockSaveResultDTO>>(this.url + '/CreateRoomBlock', payload));
  }

  /** Gia hạn khoá hỏng tạm thời (POST /ExtendRoomBlock, quyền RIÊNG Extend; K79): đóng khoá cũ + ghi khoá mới trong MỘT giao dịch ở máy chủ. Tham số: `payload` đã dựng bằng `buildExtendPayload`. Trả về: phong bì như `createRoomBlock`. */
  extendRoomBlock(payload: ExtendRoomBlockPayload): Observable<ApiResponseData<RoomBlockSaveResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<RoomBlockSaveResultDTO>>(this.url + '/ExtendRoomBlock', payload));
  }

  /** Mở khoá = đóng khoá (POST /CloseRoomBlock, quyền RIÊNG Close; K80). Lệnh chỉ mang Id (không RequestId — R-02-06-10). Tham số: `id` Id khoá. Trả về: phong bì có `data` là khoá đã đóng; đã đóng rồi ⇒ lỗi «Khoá này đã được đóng». */
  closeRoomBlock(id: number): Observable<ApiResponseData<RoomBlockDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<RoomBlockDTO>>(this.url + '/CloseRoomBlock', buildCloseBody(id)));
  }

  /**
   * Khoá phòng HÀNG LOẠT (POST /BatchCreate, quyền RIÊNG BatchCreate — Quản trị viên; R-02-05-40): «nhập MỘT bộ giá trị» (lessons #12) — `selectedIds` là ID PHÒNG (tối đa 100); GATE-08 chạy MỘT lần ở máy chủ, mỗi phòng một giao dịch.
   * Tham số: `ids` Id phòng đã chọn; `raw` giá trị form khoá. Trả về: phong bì có `data` là BulkResult (đã map từ BatchActionResult) để `runBulk` báo từng phòng.
   */
  batchCreate(ids: number[], raw: BlockFormValues): Observable<ApiResponseData<BulkResult>> {
    return this.batchAction('/BatchCreate', buildBatchBody(ids, raw));
  }
}
