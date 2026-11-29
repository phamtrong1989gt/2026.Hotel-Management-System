// room-advanced-note.service.ts — service của controller RoomAdvancedNote (Ghi chú nâng cao gắn phòng, F-02-08; api/main/RoomAdvancedNote): 4 endpoint GetByRoom · SearchNotes · Create · Delete.
// KHÔNG route / menu FE riêng — chỉ phục vụ khối con trong hộp Sửa phòng (decisions #1 / #20). Danh mục nhãn THEO KHÁCH SẠN (A-97): chỉ nhãn của khách sạn đang mở, máy chủ từ chối (403) nhãn / phòng khách sạn khác; phòng thừa hưởng phạm vi khách sạn từ Room.
// Dòng nối KHÔNG có `Id` ⇒ Gỡ đi theo hai Id (`Delete/{roomId}/{advancedNoteId}`), KHÔNG dùng `delete(id)` của lớp nền.

import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import { CreateRoomAdvancedNotePayload, RoomAdvancedNoteDTO } from './room-blocks.model';

@Injectable()
export class RoomAdvancedNoteService extends BaseCrudService<RoomAdvancedNoteDTO, CreateRoomAdvancedNotePayload> {
  constructor(
    http: HttpClient,
    appClientSettings: AppClientSettings,
    appCommon: AppCommonService,
  ) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/RoomAdvancedNote');
  }

  /** Địa chỉ gốc ô chọn nhãn của hộp Gắn (GET, Angular nối `&key=`): chỉ nhãn đang Sử dụng và CHƯA gắn cho phòng (api.yaml SearchNotes; `roomId` BẮT BUỘC). Tham số: `roomId` phòng đang mở. Trả về: URL tuyệt đối. */
  noteSearchUrl(roomId: number): string {
    return `${this.url}/SearchNotes?roomId=${roomId}`;
  }

  /** Các nhãn đã gắn cho phòng (GET /GetByRoom?roomId=, quyền Index; R-02-08-3): nhãn đã gắn rồi mới Ngừng sử dụng VẪN hiện; KHÔNG phân trang. Tham số: `roomId`. Trả về: phong bì có `data` là mảng RoomAdvancedNoteDTO. */
  getByRoom(roomId: number): Observable<ApiResponseData<RoomAdvancedNoteDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<RoomAdvancedNoteDTO[]>>(this.url + '/GetByRoom', this.appCommon.getHeaders({ roomId })));
  }

  /** Nạp nhãn ban đầu cho ô chọn của hộp Gắn (GET /SearchNotes, quyền Index; tối đa 50 mục theo Mã). Tham số: `roomId` phòng đang mở; `key` mã / tên cần tìm. Trả về: phong bì có `data` là mảng `{ id, code, name, type, displayName }`. */
  searchNotes(roomId: number, key = ''): Observable<ApiResponseData<unknown[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<unknown[]>>(this.url + '/SearchNotes', this.appCommon.getHeaders({ roomId, key })));
  }

  /** Gỡ MỘT nhãn khỏi phòng (DELETE /Delete/{roomId}/{advancedNoteId}, quyền Delete; R-02-08-6): xoá thật dòng nối, KHÔNG đổi bản ghi AdvancedNote ở danh mục Ghi chú nâng cao. LỆNH GHI ⇒ pipe không retry. Tham số: `roomId`; `advancedNoteId`. Trả về: phong bì có `data` là RoomAdvancedNoteDTO đã gỡ. */
  removeNote(roomId: number, advancedNoteId: number): Observable<ApiResponseData<RoomAdvancedNoteDTO>> {
    return this.applyMutationPipe(this.http.delete<ApiResponseData<RoomAdvancedNoteDTO>>(`${this.url}/Delete/${roomId}/${advancedNoteId}`));
  }
}
