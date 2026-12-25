// room.service.ts — gen bởi pt-dev (fe) (extends BaseCrudService). baseUrl = serverAPI + feDomain.apiPrefix (/api/main) + '/Room' (api.yaml baseRoute api/main/Room; controller = tên module = entity).
// BaseCrudService CHO SẴN searchPaged · getById · create · edit · delete · exportRequest (Xuất Excel) · importTemplate · importExcel (Nhập Excel chuẩn) — KHÔNG override. KHÔNG xoá hàng loạt / bật lại hàng loạt (R-02-05-43, decisions #6).
// Module CHỈ thêm endpoint riêng của api.yaml mà màn THỰC SỰ gọi: Count (chip trạng thái) · GetNextOrder (Thứ tự điền sẵn THEO TẦNG) · SearchZones / SearchFloors / SearchRoomTypes / SearchAdvancedNotes (ô chọn)
// · CountReferences (xoá / ngừng sử dụng) · CountReferencesBatch (hộp B24) · CheckGate (xem trước GATE-08) · PreviewRange / CreateRange (Tạo theo dải) · BatchChangeRoomType · BatchAssignNote · BatchDeactivate.
// THEO KHÁCH SẠN (H1, A-83): KHÔNG có tham số HotelId ở bất kỳ hàm nào — khách sạn do máy chủ suy từ vai trò; vai trò chưa gắn khách sạn ⇒ 400 HOTEL_NOT_ASSIGNED, Id khách sạn khác ⇒ 403 HOTEL_ACCESS_DENIED
// (cả hai do interceptor chung xử lý, fe-patterns §B26) — service KHÔNG có nhánh 403 riêng và KHÔNG gắn RAW_ERROR.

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
import {
  ROOM_ALL_STATES_PARAM, RoomBatchReferenceCountDTO, RoomCommand, RoomDTO, RoomFloorOptionDTO, RoomGateItemDTO, RoomGateKind, RoomNextOrderDTO, RoomNoteOptionDTO, RoomRangePayload, RoomRangeResultDTO,
  RoomReferenceCountDTO, RoomTypeOptionDTO, RoomZoneOptionDTO,
} from './room.model';
import { buildAssignNoteBody, buildChangeTypeBody, buildGateBody } from './room.util';

@Injectable()
export class RoomService extends BaseCrudService<RoomDTO, RoomCommand> {
  constructor(
    http: HttpClient,
    appClientSettings: AppClientSettings,
    appCommon: AppCommonService,
  ) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/Room');
  }

  /** Địa chỉ gốc để `ct-select-for-api` tự gọi tìm Khu vực (GET, Angular nối `?key=`): chỉ khu vực loại Hotel đang Sử dụng của khách sạn (api.yaml SearchZones). Trả về: URL tuyệt đối. */
  get zoneSearchUrl(): string {
    return `${this.url}/SearchZones`;
  }

  /** Địa chỉ gốc ô chọn Tầng PHỤ THUỘC Khu vực (ghép `?zoneId=`; Angular nối thêm `&key=`): khu vực chưa chọn ⇒ không có `zoneId` ⇒ máy chủ trả rỗng. Tham số: `zoneId` khu vực đang chọn (hoặc null). Trả về: URL tuyệt đối. */
  floorSearchUrl(zoneId: number | null): string {
    return zoneId ? `${this.url}/SearchFloors?zoneId=${zoneId}` : `${this.url}/SearchFloors`;
  }

  /** Địa chỉ gốc ô chọn Loại phòng (GET, `?key=`): chỉ loại phòng đang Sử dụng của khách sạn (api.yaml SearchRoomTypes). Trả về: URL tuyệt đối. */
  get roomTypeSearchUrl(): string {
    return `${this.url}/SearchRoomTypes`;
  }

  /** Địa chỉ gốc ô chọn Ghi chú của hộp hàng loạt «Gán ghi chú» (GET, `?key=`): chỉ ghi chú đang Sử dụng của khách sạn đang mở (A-97) (api.yaml SearchAdvancedNotes). Trả về: URL tuyệt đối. */
  get advancedNoteSearchUrl(): string {
    return `${this.url}/SearchAdvancedNotes`;
  }

  /**
   * Đếm cho HÀNG CHIP trạng thái (GET /Count, quyền Index): «Tất cả» + Sử dụng + Không sử dụng. Tham số: bộ lọc Khu vực / Tầng / Loại phòng / Mã đang áp (lớp nền đã bỏ cột chip `status` và phân trang).
   * Trả về: phong bì có `data` là mảng `{ status: 1 | 0 | null, count }` (BE StatusCountBuilder.BuildBool).
   */
  count(params: Record<string, unknown> = {}): Observable<ApiResponseData<StatusCountRow[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<StatusCountRow[]>>(this.url + '/Count', this.appCommon.getHeaders(params)));
  }

  /** Lấy Thứ tự điền sẵn của hộp THÊM (GET /GetNextOrder?floorId=, quyền Index; R-02-05-8): Order lớn nhất của MỌI phòng CÙNG TẦNG (kể cả Ngừng sử dụng) + 1; tầng chưa có phòng ⇒ 1. Chỉ ĐỌC. Tham số: `floorId`. Trả về: phong bì có `data` là `{ order }`. */
  getNextOrder(floorId: number): Observable<ApiResponseData<RoomNextOrderDTO>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<RoomNextOrderDTO>>(this.url + '/GetNextOrder', this.appCommon.getHeaders({ floorId })));
  }

  /** Nạp Khu vực ban đầu cho ô chọn (GET /SearchZones, quyền Index): tối đa 20 mục theo Mã; `key` rỗng ⇒ đầu danh sách. Tham số: `key` chuỗi tìm. Trả về: phong bì có `data` là mảng `{ id, code, name, displayName }`. */
  searchZones(key = ''): Observable<ApiResponseData<RoomZoneOptionDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<RoomZoneOptionDTO[]>>(this.url + '/SearchZones', this.appCommon.getHeaders({ key })));
  }

  /** Nạp Tầng ban đầu của MỘT khu vực (GET /SearchFloors?zoneId=, quyền Index): chỉ tầng đang Sử dụng của khu vực đó. Tham số: `zoneId`; `key` chuỗi tìm. Trả về: phong bì có `data` là mảng tầng rút gọn. */
  searchFloors(zoneId: number, key = ''): Observable<ApiResponseData<RoomFloorOptionDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<RoomFloorOptionDTO[]>>(this.url + '/SearchFloors', this.appCommon.getHeaders({ zoneId, key })));
  }

  /** Nạp Loại phòng ban đầu cho ô chọn (GET /SearchRoomTypes, quyền Index): loại phòng đang Sử dụng. Tham số: `key`. Trả về: phong bì có `data` là mảng loại phòng rút gọn. */
  searchRoomTypes(key = ''): Observable<ApiResponseData<RoomTypeOptionDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<RoomTypeOptionDTO[]>>(this.url + '/SearchRoomTypes', this.appCommon.getHeaders({ key })));
  }

  /**
   * Nạp MỌI khu vực (kể cả đã Ngừng sử dụng — phòng cũ vẫn nằm ở đó) cho ô LỌC cột Khu vực nạp sẵn khi mở màn (GET /SearchZones?activeOnly=false, quyền Index): tối đa 20 mục theo Mã.
   * Trả về: phong bì có `data` là mảng khu vực rút gọn. Lệnh ĐỌC nên dùng pipe mặc định.
   */
  searchFilterZones(): Observable<ApiResponseData<RoomZoneOptionDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<RoomZoneOptionDTO[]>>(`${this.url}/SearchZones?${ROOM_ALL_STATES_PARAM}`, this.appCommon.getHeaders({ key: '' })));
  }

  /** Nạp MỌI tầng (kể cả đã Ngừng sử dụng) của MỘT khu vực cho ô LỌC cột Tầng (GET /SearchFloors?zoneId=&activeOnly=false, quyền Index): tối đa 20 mục theo Thứ tự rồi Mã. Tham số: `zoneId`. Trả về: phong bì có `data` là mảng tầng rút gọn. */
  searchFilterFloors(zoneId: number): Observable<ApiResponseData<RoomFloorOptionDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<RoomFloorOptionDTO[]>>(`${this.url}/SearchFloors?${ROOM_ALL_STATES_PARAM}`, this.appCommon.getHeaders({ zoneId, key: '' })));
  }

  /** Nạp MỌI loại phòng (kể cả đã Ngừng sử dụng) cho ô LỌC cột Loại phòng (GET /SearchRoomTypes?activeOnly=false, quyền Index): tối đa 20 mục theo Thứ tự rồi Mã. Trả về: phong bì có `data` là mảng loại phòng rút gọn. */
  searchFilterRoomTypes(): Observable<ApiResponseData<RoomTypeOptionDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<RoomTypeOptionDTO[]>>(`${this.url}/SearchRoomTypes?${ROOM_ALL_STATES_PARAM}`, this.appCommon.getHeaders({ key: '' })));
  }

  /** Nạp Ghi chú ban đầu cho hộp «Gán ghi chú» (GET /SearchAdvancedNotes, quyền Index): ghi chú đang Sử dụng của khách sạn đang mở (A-97). Tham số: `key`. Trả về: phong bì có `data` là mảng ghi chú rút gọn. */
  searchAdvancedNotes(key = ''): Observable<ApiResponseData<RoomNoteOptionDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<RoomNoteOptionDTO[]>>(this.url + '/SearchAdvancedNotes', this.appCommon.getHeaders({ key })));
  }

  /**
   * Đếm bản ghi đang tham chiếu MỘT phòng theo từng bảng (GET /CountReferences/{id}, quyền Index; DC-12): hộp Xoá gọi trước khi hỏi xác nhận, hộp cảnh báo «Vẫn lưu» gọi khi Trạng thái bật → tắt.
   * Tham số: `id` phòng. Trả về: phong bì có `data` là mảng `{ tableName, count }` chỉ gồm bảng có count > 0 (rỗng = không còn tham chiếu). Id khách sạn khác ⇒ 403. Chỉ đọc.
   */
  countReferences(id: number): Observable<ApiResponseData<RoomReferenceCountDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<RoomReferenceCountDTO[]>>(`${this.url}/CountReferences/${id}`));
  }

  /**
   * Đếm tham chiếu theo TỪNG DÒNG đã chọn (POST /CountReferencesBatch, quyền Index, tối đa 100 Id): nuôi hộp B24 «Ngừng sử dụng hàng loạt» (R-02-05-15). Tham số: `ids`.
   * Trả về: phong bì có `data` là mảng `{ id, code, count }` chỉ gồm phòng ĐANG Sử dụng có count > 0 (rỗng = không bị cản). Chỉ đọc (POST vì thân mang danh sách Id) ⇒ pipe mặc định.
   */
  countReferencesBatch(ids: number[]): Observable<ApiResponseData<RoomBatchReferenceCountDTO[]>> {
    const body: BatchActionRequest<unknown> = { selectedIds: ids };
    return this.applyDefaultPipe(this.http.post<ApiResponseData<RoomBatchReferenceCountDTO[]>>(`${this.url}/CountReferencesBatch`, body));
  }

  /**
   * XEM TRƯỚC cổng GATE-08 (POST /CheckGate, quyền Edit; R-02-05-11 / 36): chạy cổng MỘT lần cho cả tập phòng, KHÔNG ghi. Tham số: `roomIds` (1–100); `kind` loại thay đổi.
   * Trả về: phong bì có `data` là mảng `{ roomId, code, verdict, message }` (Hợp lệ 0 / Cảnh báo 1 / Chặn 2). Chỉ đọc ⇒ pipe mặc định.
   */
  checkGate(roomIds: number[], kind: RoomGateKind): Observable<ApiResponseData<RoomGateItemDTO[]>> {
    return this.applyDefaultPipe(this.http.post<ApiResponseData<RoomGateItemDTO[]>>(`${this.url}/CheckGate`, buildGateBody(roomIds, kind)));
  }

  /** Tạo theo dải — XEM TRƯỚC (POST /PreviewRange, quyền Edit; R-02-05-21…25): KHÔNG ghi gì, trả toàn bộ dòng Hợp lệ / Bỏ qua / Chặn. Tham số: `payload` thông số dải. Trả về: phong bì có `data` là RoomRangeResultDTO. Chỉ đọc ⇒ pipe mặc định. */
  previewRange(payload: RoomRangePayload): Observable<ApiResponseData<RoomRangeResultDTO>> {
    return this.applyDefaultPipe(this.http.post<ApiResponseData<RoomRangeResultDTO>>(`${this.url}/PreviewRange`, payload));
  }

  /** Tạo theo dải — TẠO (POST /CreateRange, quyền Edit; R-02-05-26 / 27): máy chủ KIỂM LẠI; có dòng Chặn ⇒ không tạo phòng nào; mỗi phòng một giao dịch. LỆNH GHI ⇒ pipe không retry. Tham số: `payload` thông số dải. Trả về: phong bì có `data` là RoomRangeResultDTO (Đã tạo / Bỏ qua / Lỗi từng mã). */
  createRange(payload: RoomRangePayload): Observable<ApiResponseData<RoomRangeResultDTO>> {
    return this.applyMutationPipe(this.http.post<ApiResponseData<RoomRangeResultDTO>>(`${this.url}/CreateRange`, payload));
  }

  /** Đổi loại phòng hàng loạt (POST /BatchChangeRoomType, quyền Edit; R-02-05-39): «nhập MỘT giá trị» (lessons #12). GATE-08 chạy MỘT lần ở máy chủ; Chặn ⇒ dòng lỗi GATE_BLOCKED / GATE_UNAVAILABLE. Tham số: `ids`; `roomTypeId` loại mới. Trả về: phong bì có `data` là BulkResult. */
  batchChangeRoomType(ids: number[], roomTypeId: number): Observable<ApiResponseData<BulkResult>> {
    return this.batchAction('/BatchChangeRoomType', buildChangeTypeBody(ids, roomTypeId));
  }

  /** Gán MỘT ghi chú nâng cao hàng loạt (POST /BatchAssignNote, quyền Edit; R-02-05-38): phòng đã có ghi chú ⇒ dòng Bỏ qua «Đã gắn ghi chú này»; KHÔNG qua GATE-08. Tham số: `ids`; `advancedNoteId` ghi chú. Trả về: phong bì có `data` là BulkResult. */
  batchAssignNote(ids: number[], advancedNoteId: number): Observable<ApiResponseData<BulkResult>> {
    return this.batchAction('/BatchAssignNote', buildAssignNoteBody(ids, advancedNoteId));
  }

  /** Ngừng sử dụng hàng loạt (POST /BatchDeactivate, quyền Edit; R-02-05-39): GATE-08 MỘT lần; phòng đã ngừng ⇒ coi là xong. Máy chủ KHÔNG ép cờ xác nhận — bước hộp B24 là của giao diện (decisions #13). Tham số: `ids`; `note` ghi chú (tuỳ chọn). Trả về: phong bì có `data` là BulkResult. */
  batchDeactivate(ids: number[], note?: string): Observable<ApiResponseData<BulkResult>> {
    return this.batchAction('/BatchDeactivate', { selectedIds: ids, note });
  }
}
