// room-blocks.model.ts — kiểu của HAI khối con nằm trong hộp Sửa phòng (decisions #1 / #20, screens.yaml RoomForm): Phòng thông nhau (controller RoomConnection, F-02-07) và
// Ghi chú nâng cao gắn phòng (controller RoomAdvancedNote, F-02-08). KHÔNG route / menu riêng; mỗi khối gọi controller RIÊNG và hiện nút theo quyền của controller con (Index · Edit · Delete), KHÔNG theo quyền Room.
// DTO khớp RoomConnectionDTO / RoomAdvancedNoteDTO của BE; lệnh Thêm khai `number | null` (BE dùng `int?` + [Required] — không âm thầm 0).

/** Một phòng đang thông nhau với phòng đang mở (RoomConnectionDTO): `roomId` = phòng đang mở, `otherRoomId` = phòng kia; BE đã đảo cặp về phía người dùng (R-02-07-9). */
export interface RoomConnectionDTO {
  roomId: number;
  otherRoomId: number;
  code: string;
  zoneName: string;
  floorName: string;
  roomTypeName: string;
  otherStatus: boolean;
}

/** Một phòng của ô chọn «Thêm phòng thông nhau» (RoomConnectionRoomOptionDTO): `displayName` = «Mã - Tầng - Loại phòng». */
export interface RoomConnectionRoomOptionDTO { id: number; code: string; floorName: string; roomTypeName: string; displayName: string; }

/** Lệnh Thêm phòng thông nhau (CreateRoomConnectionCommand): máy chủ tự sắp thứ tự cặp (R-02-07-1). */
export interface CreateRoomConnectionPayload { roomId: number | null; connectedRoomId: number | null; }

/** Một ghi chú nâng cao đã gắn cho phòng (RoomAdvancedNoteDTO): `type` trống = «Chưa phân loại»; `status` là trạng thái HIỆN TẠI của nhãn (nhãn đã gắn rồi mới Ngừng sử dụng VẪN hiện — R-02-08-3). */
export interface RoomAdvancedNoteDTO {
  roomId: number;
  advancedNoteId: number;
  code: string;
  name: string;
  type?: number | null;
  status: boolean;
}

/** Một nhãn của ô chọn «Gắn ghi chú» (RoomAdvancedNoteOptionDTO): chỉ nhãn đang Sử dụng chưa gắn cho phòng. */
export interface RoomAdvancedNoteOptionDTO { id: number; code: string; name: string; type?: number | null; displayName: string; }

/** Lệnh Gắn ghi chú (CreateRoomAdvancedNoteCommand). */
export interface CreateRoomAdvancedNotePayload { roomId: number | null; advancedNoteId: number | null; }
