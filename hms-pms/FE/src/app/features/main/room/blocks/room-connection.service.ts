// room-connection.service.ts — service của controller RoomConnection (Phòng thông nhau, F-02-07; api/main/RoomConnection): 4 endpoint GetByRoom · SearchRooms · Create · Delete. KHÔNG route / menu FE riêng —
// service chỉ phục vụ khối con trong hộp Sửa phòng (decisions #1 / #20). THEO KHÁCH SẠN (thừa hưởng từ Room): KHÔNG tham số HotelId; phòng khách sạn khác ⇒ 403 do interceptor chung xử lý.
// Cặp phòng KHÔNG có `Id` ⇒ Xoá đi theo hai Id phòng (`Delete/{roomId}/{otherRoomId}`), KHÔNG dùng `delete(id)` của lớp nền.

import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { AppClientSettings } from '@core/services/settings.service';
import { AppCommonService } from '@core/services/app.common.service';
import { BaseCrudService } from '@core/base/base-crud.service';
import { ApiResponseData } from '@core/models/app.model';
import { CreateRoomConnectionPayload, RoomConnectionDTO } from './room-blocks.model';

@Injectable()
export class RoomConnectionService extends BaseCrudService<RoomConnectionDTO, CreateRoomConnectionPayload> {
  constructor(
    http: HttpClient,
    appClientSettings: AppClientSettings,
    appCommon: AppCommonService,
  ) {
    super(http, appCommon, appClientSettings.settings.serverAPI + '/api/main/RoomConnection');
  }

  /** Địa chỉ gốc ô chọn phòng của hộp Thêm (GET, Angular nối `&key=`): chỉ phòng đang Sử dụng, khác phòng đang mở, chưa thông nhau với nó (api.yaml SearchRooms; `roomId` BẮT BUỘC). Tham số: `roomId` phòng đang mở. Trả về: URL tuyệt đối. */
  roomSearchUrl(roomId: number): string {
    return `${this.url}/SearchRooms?roomId=${roomId}`;
  }

  /** Các phòng đang thông nhau với phòng đang mở (GET /GetByRoom?roomId=, quyền Index; R-02-07-9): đọc CẢ HAI chiều của cặp, KHÔNG phân trang. Tham số: `roomId`. Trả về: phong bì có `data` là mảng RoomConnectionDTO. */
  getByRoom(roomId: number): Observable<ApiResponseData<RoomConnectionDTO[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<RoomConnectionDTO[]>>(this.url + '/GetByRoom', this.appCommon.getHeaders({ roomId })));
  }

  /** Nạp phòng ban đầu cho ô chọn của hộp Thêm (GET /SearchRooms, quyền Index; phân trang ở máy chủ, mặc định 50). Tham số: `roomId` phòng đang mở; `key` mã cần tìm. Trả về: phong bì có `data` là mảng `{ id, code, floorName, roomTypeName, displayName }`. */
  searchRooms(roomId: number, key = ''): Observable<ApiResponseData<unknown[]>> {
    return this.applyDefaultPipe(this.http.get<ApiResponseData<unknown[]>>(this.url + '/SearchRooms', this.appCommon.getHeaders({ roomId, key })));
  }

  /** Gỡ MỘT cặp phòng thông nhau (DELETE /Delete/{roomId}/{otherRoomId}, quyền Delete; R-02-07-7): xoá thật dòng nối, đơn đã xếp phòng không đổi; hai Id theo thứ tự bất kỳ. LỆNH GHI ⇒ pipe không retry. Tham số: `roomId`; `otherRoomId`. Trả về: phong bì có `data` là RoomConnectionDTO đã gỡ. */
  removePair(roomId: number, otherRoomId: number): Observable<ApiResponseData<RoomConnectionDTO>> {
    return this.applyMutationPipe(this.http.delete<ApiResponseData<RoomConnectionDTO>>(`${this.url}/Delete/${roomId}/${otherRoomId}`));
  }
}
